let oidcConfig: Oidc.UserManagerSettings = {
	userStore: new Oidc.WebStorageStateStore({ store: window.localStorage }),
	authority: window.location.origin,
	client_id: "js",
	redirect_uri: `${window.location.origin}/callback.html`,
	silent_redirect_uri: `${window.location.origin}/silent-callback.html`,
	response_type: "code",
	scope: "openid profile IdentityServerApi offline_access",
	post_logout_redirect_uri: window.location.origin,
	// Default true; check-session iframe + polling adds load work and fights CSP in Dev.
	monitorSession: false,
};

let oidcManager = new Oidc.UserManager(oidcConfig);