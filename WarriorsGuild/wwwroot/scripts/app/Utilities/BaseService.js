var __defProp = Object.defineProperty;
var __getOwnPropSymbols = Object.getOwnPropertySymbols;
var __hasOwnProp = Object.prototype.hasOwnProperty;
var __propIsEnum = Object.prototype.propertyIsEnumerable;
var __defNormalProp = (obj, key, value) => key in obj ? __defProp(obj, key, { enumerable: true, configurable: true, writable: true, value }) : obj[key] = value;
var __spreadValues = (a, b) => {
  for (var prop in b || (b = {}))
    if (__hasOwnProp.call(b, prop))
      __defNormalProp(a, prop, b[prop]);
  if (__getOwnPropSymbols)
    for (var prop of __getOwnPropSymbols(b)) {
      if (__propIsEnum.call(b, prop))
        __defNormalProp(a, prop, b[prop]);
    }
  return a;
};
var WarriorsGuild;
((WarriorsGuild2) => {
  class BaseService {
    constructor() {
      this._CSRF_TOKEN_KEY = "X-XSRF-Token";
      this.userManager = oidcManager;
      this.siteUrl = "/";
      this._prepareAjaxPromise = null;
      this._authPrefilterRegistered = false;
      this.put = (options) => {
        $.ajax(__spreadValues({
          method: "put",
          contentType: "application/json; charset=utf-8"
        }, options));
      };
      this.post = (options) => {
        $.ajax(__spreadValues({
          method: "post",
          contentType: "application/json; charset=utf-8"
        }, options));
      };
      this.get = (options) => {
        $.ajax(__spreadValues({
          method: "get",
          contentType: "application/json; charset=utf-8"
        }, options));
      };
      var self = this;
      var ajaxHeaders = {};
      var VERIFICATION_TOKEN_CSS_SELECTOR = 'input[name="__RequestVerificationToken"]';
      if ($(VERIFICATION_TOKEN_CSS_SELECTOR).length > 0) {
        ajaxHeaders[this._CSRF_TOKEN_KEY] = $($(VERIFICATION_TOKEN_CSS_SELECTOR)[$(VERIFICATION_TOKEN_CSS_SELECTOR).length - 1]).val();
      }
      $(document).ajaxSend(function(event, request, settings) {
        if (!settings.crossDomain) {
          request.setRequestHeader(self._CSRF_TOKEN_KEY, $($(VERIFICATION_TOKEN_CSS_SELECTOR)[$(VERIFICATION_TOKEN_CSS_SELECTOR).length - 1]).val());
        }
      });
      this.hydrateAccessTokenFromStore();
      this.installAuthAjaxSetup();
    }
    /** OIDC WebStorageStateStore key: oidc.user:{authority}:{client_id} */
    oidcUserStorageKey() {
      const authority = oidcConfig && oidcConfig.authority || window.location.origin;
      const clientId = oidcConfig && oidcConfig.client_id || "js";
      return `oidc.user:${authority}:${clientId}`;
    }
    hydrateAccessTokenFromStore() {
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
      }
      return null;
    }
    installAuthAjaxSetup() {
      const self = this;
      $.ajaxSetup({
        beforeSend: function(xhr) {
          const token = self.accessToken || self.hydrateAccessTokenFromStore();
          if (token) {
            xhr.setRequestHeader("Authorization", `Bearer ${token}`);
          }
        }
      });
    }
    /** Registers 401 retry prefilter; resolves after getUser (redirect if requireUser). Safe to call repeatedly. */
    prepareAjax(requireUser = true) {
      this.hydrateAccessTokenFromStore();
      this.installAuthAjaxSetup();
      if (this._prepareAjaxPromise) {
        return this._prepareAjaxPromise;
      }
      let self = this;
      this._prepareAjaxPromise = this.userManager.getUser().then(function(user) {
        if (user) {
          self.accessToken = user.access_token;
          self.refreshToken = user.refresh_token;
          self.installAuthAjaxSetup();
          if (!self._authPrefilterRegistered) {
            self._authPrefilterRegistered = true;
            $.ajaxPrefilter(function(options, originalOptions, jqXHR) {
              let retryMax = 2;
              if (originalOptions["retryCount"]) {
                originalOptions["retryCount"]++;
              } else {
                originalOptions["retryCount"] = 1;
                originalOptions["_error"] = originalOptions.error;
              }
              ;
              options.error = function(xhr, _textStatus, _errorThrown) {
                if (originalOptions["retryCount"] >= retryMax || xhr.status !== 401) {
                  if (originalOptions["_error"]) originalOptions["_error"](xhr, _textStatus, _errorThrown);
                  return;
                }
                ;
                self.userManager.signinSilent().then(function(t) {
                  if (t && t.access_token) {
                    self.accessToken = t.access_token;
                    self.installAuthAjaxSetup();
                  }
                  return $.ajax(originalOptions);
                }).catch(function(e) {
                  console.error(e);
                });
              };
            });
          }
        } else {
          if (requireUser) {
            self.userManager.signinRedirect({ state: { user_callback_page: window.location } });
          }
        }
      });
      return this._prepareAjaxPromise;
    }
    // Data access operations
    setAccessToken(accessToken) {
      sessionStorage.setItem("accessToken", accessToken);
      this.accessToken = accessToken;
    }
    getAccessToken() {
      const token = this.accessToken || this.hydrateAccessTokenFromStore();
      if (token) {
        return token;
      }
      oidcManager.getUser().then((user) => {
        if (user) {
          this.accessToken = user.access_token;
          this.refreshToken = user.refresh_token;
          this.installAuthAjaxSetup();
          log("User logged in");
        } else {
          log("User not logged in");
        }
      });
      return this.accessToken;
    }
    removeAccessToken() {
      sessionStorage.removeItem("accessToken");
      this.accessToken = null;
    }
  }
  WarriorsGuild2.BaseService = BaseService;
  WarriorsGuild2.serviceBase = new BaseService();
})(WarriorsGuild || (WarriorsGuild = {}));
(function __wgMerge__(g, ns) {
  g.WarriorsGuild = g.WarriorsGuild || {};
  for (var k in ns) g.WarriorsGuild[k] = ns[k];
})(typeof globalThis !== "undefined" ? globalThis : window, WarriorsGuild);
//# sourceMappingURL=BaseService.js.map
