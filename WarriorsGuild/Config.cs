using IdentityServer4;
using IdentityServer4.Models;

namespace WarriorsGuild
{
    public class Config
    {
        public static IEnumerable<ApiScope> ApiScopes =>
           new List<ApiScope>
           {
            new ApiScope("api1", "My API"),
            new ApiScope(IdentityServerConstants.LocalApi.ScopeName, "WarriorsGuild")
           };

        public static IEnumerable<Client> GetClients( IConfiguration Configuration )
        {
            var host = Configuration[ "Authentication:IdentityServer:Host" ]; //https://localhost:5000
            if ( string.IsNullOrWhiteSpace( host ) )
            {
                host = "https://localhost:5000";
            }
            var browserOrigins = BrowserOrigins( host );
            var jsRedirectUris = new List<string>();
            foreach ( var origin in browserOrigins )
            {
                jsRedirectUris.Add( origin + "/callback.html" );
                jsRedirectUris.Add( origin + "/silent-callback.html" );
            }
            return new List<Client>
            {
                new Client
                {
                    ClientId = "warriorsGuildMAUI",
                    ClientName = "Warrior Guild Mobile",
                    // This client is used for interactive login from the MAUI/mobile client,
                    // enable the authorization code flow.
                    AllowedGrantTypes = GrantTypes.Code,
                    AlwaysSendClientClaims = true,
                    //UpdateAccessTokenClaimsOnRefresh = true,
                    //AlwaysIncludeUserClaimsInIdToken = true,

                    RequireConsent = false,

                    ClientSecrets =
                    {
                        new Secret(Configuration["Authentication:IdentityServer:SecretKey"].Sha256())
                    },

                    RedirectUris           = { $"{host}/signin-oidc" },
                    FrontChannelLogoutUri = $"{host}/signout-oidc",
                    PostLogoutRedirectUris = { $"{host}/signout-callback-oidc" },

                    AllowedScopes =
                    {
                        IdentityServerConstants.StandardScopes.OpenId,
                        IdentityServerConstants.StandardScopes.Profile,
                        "api1",
                        "wg_api",
                        IdentityServerConstants.LocalApi.ScopeName,
                        "role"
                    },
                    AllowOfflineAccess = true,
                    AccessTokenLifetime = 3600,
                    AbsoluteRefreshTokenLifetime = 2592000,
                    SlidingRefreshTokenLifetime = 1296000
                },
                new Client
                {
                    ClientId = "warriorsGuildMVC",
                    ClientName = "Warrior Guild Client",
                    // This is the MVC application client which uses the authorization
                    // code flow (OIDC). Configure as such.
                    AllowedGrantTypes = GrantTypes.Code,
                    AlwaysSendClientClaims = true,
                    //UpdateAccessTokenClaimsOnRefresh = true,
                    //AlwaysIncludeUserClaimsInIdToken = true,

                    RequireConsent = false,

                    ClientSecrets =
                    {
                        new Secret(Configuration["Authentication:IdentityServer:SecretKey"].Sha256())
                    },

                    RedirectUris           = { $"{host}/signin-oidc" },
                    FrontChannelLogoutUri = $"{host}/signout-oidc",
                    PostLogoutRedirectUris = { $"{host}/signout-callback-oidc" },

                    AllowedScopes =
                    {
                        IdentityServerConstants.StandardScopes.OpenId,
                        IdentityServerConstants.StandardScopes.Profile,
                        "api1",
                        "wg_api",
                        IdentityServerConstants.LocalApi.ScopeName,
                        "role"
                    },
                    AllowOfflineAccess = true,
                    AccessTokenLifetime = 3600,
                    AbsoluteRefreshTokenLifetime = 2592000,
                    SlidingRefreshTokenLifetime = 1296000
                },
                new Client
                {
                    ClientId = "js",
                    ClientName = "JavaScript Client",
                    // This is a public Single Page Application (SPA). Use the
                    // authorization code flow with PKCE (recommended for SPAs).
                    AllowedGrantTypes = GrantTypes.Code,
                    RequirePkce = true,
                    RequireClientSecret = false,
                    AllowAccessTokensViaBrowser = true,
                    AlwaysIncludeUserClaimsInIdToken = true,
                    RefreshTokenUsage = TokenUsage.ReUse,

                    RedirectUris = jsRedirectUris,
                    PostLogoutRedirectUris = browserOrigins.ToList(),
                    AllowedCorsOrigins = browserOrigins.ToList(),
                    // Explicitly enable this public client
                    Enabled = true,
                    AllowOfflineAccess = true,

                    AllowedScopes =
                    {
                        IdentityServerConstants.StandardScopes.OpenId,
                        IdentityServerConstants.StandardScopes.Profile,
                        "api1",
                        IdentityServerConstants.LocalApi.ScopeName,
                        "role"
                    },
                    AccessTokenLifetime = 3600,
                    AbsoluteRefreshTokenLifetime = 2592000,
                    SlidingRefreshTokenLifetime = 1296000
                }
            };
        }

        public static IEnumerable<IdentityResource> IdentityResources =
            new List<IdentityResource>
            {
                new IdentityResources.OpenId(),
                new IdentityResources.Profile(),
                new IdentityResources.Address(),
                new IdentityResource("role", "User role(s)", new List<string> { "Admin","Warrior","Guardian" }),
                new IdentityResource("position", "Your position", new List<string> { "position" }),
                new IdentityResource("country", "Your country", new List<string> { "country" })
            };

        /// <summary>
        /// Origins the browser actually uses. Loopback also includes the IIS Express HTTPS port
        /// and the HTTP binding, which differ from Authentication:IdentityServer:Host.
        /// </summary>
        private static List<string> BrowserOrigins( string host )
        {
            var origins = new List<string>();
            AddOrigin( origins, host );

            if ( Uri.TryCreate( host, UriKind.Absolute, out var configured ) && configured.IsLoopback )
            {
                AddOrigin( origins, "https://localhost:5000" );
                AddOrigin( origins, "https://localhost:5001" );
                AddOrigin( origins, "http://localhost:5000" );
            }

            return origins;
        }

        private static void AddOrigin( List<string> origins, string candidate )
        {
            if ( string.IsNullOrWhiteSpace( candidate ) )
            {
                return;
            }

            var origin = candidate.TrimEnd( '/' );
            if ( !origins.Contains( origin, StringComparer.OrdinalIgnoreCase ) )
            {
                origins.Add( origin );
            }
        }

        public static IEnumerable<ApiResource> Apis = new List<ApiResource>
            {
                //new ApiResource("api1", "My API"),
                //new ApiResource("wg_api", "WarriorsGuild API"),
                // local API
                new ApiResource(IdentityServerConstants.LocalApi.ScopeName)
            };
    }
}
