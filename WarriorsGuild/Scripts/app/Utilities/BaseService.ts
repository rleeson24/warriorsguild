namespace WarriorsGuild {
    export class BaseService {
        _CSRF_TOKEN_KEY: string = "X-XSRF-Token";
        userManager: Oidc.UserManager = oidcManager;
        accessToken: string;
        siteUrl: string = "/";
        refreshToken: string;
		private _prepareAjaxPromise: Promise<void> = null;
		private _authPrefilterRegistered = false;
		private _silentRenew: Promise<Oidc.User> = null;

        constructor() {
            var self = this;

            var ajaxHeaders = {};
            var VERIFICATION_TOKEN_CSS_SELECTOR = 'input[name="__RequestVerificationToken"]';
            if ($(VERIFICATION_TOKEN_CSS_SELECTOR).length > 0) {
                ajaxHeaders[this._CSRF_TOKEN_KEY] = $($(VERIFICATION_TOKEN_CSS_SELECTOR)[$(VERIFICATION_TOKEN_CSS_SELECTOR).length - 1]).val();
            }
            $(document).ajaxSend(function (event, request: JQueryXHR, settings) {
                if (!settings.crossDomain) {
                    request.setRequestHeader(self._CSRF_TOKEN_KEY, <string>$($(VERIFICATION_TOKEN_CSS_SELECTOR)[$(VERIFICATION_TOKEN_CSS_SELECTOR).length - 1]).val());
                }
            });

			// Hydrate from localStorage immediately so Sammy routes can fire with Bearer
			// without waiting on oidc getUser()'s promise tick.
			this.hydrateAccessTokenFromStore();
			this.installAuthAjaxSetup();
        }

		/** OIDC WebStorageStateStore key: oidc.user:{authority}:{client_id} */
		private oidcUserStorageKey(): string {
			const authority = (oidcConfig && oidcConfig.authority) || window.location.origin;
			const clientId = (oidcConfig && oidcConfig.client_id) || 'js';
			return `oidc.user:${authority}:${clientId}`;
		}

		hydrateAccessTokenFromStore(): string {
			if (this.accessToken) {
				return this.accessToken;
			}
			try {
				const raw = window.localStorage.getItem(this.oidcUserStorageKey());
				if (!raw) {
					return null;
				}
				const user = JSON.parse(raw);
				if (user && user.access_token) {
					this.accessToken = user.access_token;
					this.refreshToken = user.refresh_token;
					return this.accessToken;
				}
			} catch (_e) {
				/* ignore corrupt storage */
			}
			return null;
		}

		private installAuthAjaxSetup(): void {
			const self = this;
			$.ajaxSetup({
				beforeSend: function (xhr) {
					const token = self.accessToken || self.hydrateAccessTokenFromStore();
					if (token) {
						xhr.setRequestHeader("Authorization", `Bearer ${token}`);
					}
				}
			});
		}

		private _interactiveRedirectStarted = false;

		private renewSilently(): Promise<Oidc.User> {
			if (this._silentRenew) {
				return this._silentRenew;
			}
			var self = this;
			this._silentRenew = this.userManager.signinSilent().then(function (user) {
				self._silentRenew = null;
				return user;
			}, function (err) {
				self._silentRenew = null;
				throw err;
			});
			return this._silentRenew;
		}

		private rememberUser(user: Oidc.User): void {
			if (!user) {
				return;
			}
			this.accessToken = user.access_token;
			this.refreshToken = user.refresh_token;
			this.installAuthAjaxSetup();
		}

		/** prompt=none failed because the Identity cookie is missing. A full-page redirect is the only next step. */
		private requiresInteractiveLogin(err: any): boolean {
			var code = err && (err.error || err.message) || "";
			code = String(code);
			return code.indexOf("login_required") >= 0
				|| code.indexOf("interaction_required") >= 0
				|| code.indexOf("consent_required") >= 0
				|| code.indexOf("account_selection_required") >= 0;
		}

		private redirectForLogin(): void {
			if (this._interactiveRedirectStarted) {
				return;
			}
			this._interactiveRedirectStarted = true;
			this.userManager.signinRedirect({ state: { user_callback_page: window.location.href } });
		}

		private ensureAuthPrefilter(): void {
			if (this._authPrefilterRegistered) {
				return;
			}
			this._authPrefilterRegistered = true;
			var self = this;
			$.ajaxPrefilter(function (options, originalOptions, jqXHR) {
				let retryMax = 2;

				if (originalOptions['retryCount']) {
					originalOptions['retryCount']++;
				} else {
					originalOptions['retryCount'] = 1;
					originalOptions['_error'] = originalOptions.error;
				};

				options.error = function (xhr, textStatus, errorThrown) {
					if (originalOptions['retryCount'] >= retryMax || (xhr.status !== 401)) {
						if (originalOptions['_error']) originalOptions['_error'](xhr, textStatus, errorThrown);
						return;
					};
					self.renewSilently().then(function (t) {
						if (t && t.access_token) {
							self.rememberUser(t);
						}
						return $.ajax(originalOptions);
					}).catch(function (e) {
						console.error(e);
						var errorCode = e && (e.error || e.message) || "";
						if (String(errorCode).indexOf("invalid_grant") >= 0) {
							self.removeAccessToken();
							self.refreshToken = null;
							self.userManager.removeUser().then(function () {
								return self.renewSilently();
							}).then(function (user) {
								if (user && user.access_token) {
									self.rememberUser(user);
									return $.ajax(originalOptions);
								}
							}).catch(function (silentError) {
								console.error(silentError);
								if (self.requiresInteractiveLogin(silentError)) {
									self.redirectForLogin();
									return;
								}
								if (originalOptions['_error']) originalOptions['_error'](xhr, textStatus, errorThrown);
							});
							return;
						}
						if (self.requiresInteractiveLogin(e)) {
							self.redirectForLogin();
							return;
						}
						if (originalOptions['_error']) originalOptions['_error'](xhr, textStatus, errorThrown);
					});
				};
			});
		}

		/** Registers the 401 retry prefilter and resolves once a token is available. Safe to call repeatedly. */
		prepareAjax(requireUser: boolean = true): Promise<void> {
			this.hydrateAccessTokenFromStore();
			this.installAuthAjaxSetup();
			this.ensureAuthPrefilter();

			if (this._prepareAjaxPromise) {
				return this._prepareAjaxPromise;
			}
			let self = this;
			this._prepareAjaxPromise = this.userManager.getUser().then(function (user) {
				if (user && user.access_token) {
					self.rememberUser(user);
					return;
				}
				if (!requireUser) {
					return;
				}
				return self.renewSilently().then(function (silentUser) {
					if (silentUser && silentUser.access_token) {
						self.rememberUser(silentUser);
					}
				}).catch(function (e) {
					console.error(e);
					if (self.requiresInteractiveLogin(e)) {
						self.redirectForLogin();
					}
				});
			});
			return this._prepareAjaxPromise;
		}
		// Data access operations
		setAccessToken(accessToken): void {
			sessionStorage.setItem("accessToken", accessToken);
			this.accessToken = accessToken;
		};

        getAccessToken(): string {
			const token = this.accessToken || this.hydrateAccessTokenFromStore();
			if (token) {
				return token;
			}
			// Fall back to async hydrate for first-time login races; callers that need a
			// guaranteed token should go through prepareAjax / serviceBase get|post|put.
			oidcManager.getUser().then((user) => {
				if (user) {
					this.accessToken = user.access_token;
					this.refreshToken = user.refresh_token;
					this.installAuthAjaxSetup();
					log("User logged in");
				}
				else {
					log("User not logged in");
				}
			});
			return this.accessToken;
        };

        removeAccessToken(): void {
            sessionStorage.removeItem("accessToken");
			this.accessToken = null;
        };

		put = (options) => {
			$.ajax({
				method: 'put',
				contentType: "application/json; charset=utf-8",
				...options
			})
		}

		post = (options) => {
			$.ajax({
				method: 'post',
				contentType: "application/json; charset=utf-8",
				...options
			})
		}

		get = (options) => {
			$.ajax({
				method: 'get',
				contentType: "application/json; charset=utf-8",
				...options
			})
        }

		delete = (options) => {
			$.ajax({
				method: 'delete',
				contentType: "application/json; charset=utf-8",
				...options
			})
		}
    }

	export const serviceBase = new BaseService();
}
(function __wgMerge__(g: any, ns: any) { g.WarriorsGuild = g.WarriorsGuild || {}; for (var k in ns) g.WarriorsGuild[k] = (ns as any)[k]; })(typeof globalThis !== 'undefined' ? globalThis : window, WarriorsGuild);
export {};
