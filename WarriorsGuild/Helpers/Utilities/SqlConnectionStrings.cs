using Microsoft.Data.SqlClient;

namespace WarriorsGuild.Helpers.Utilities
{
    public static class SqlConnectionStrings
    {
        public static string? GetDefaultConnection( IConfiguration configuration, IHostEnvironment environment )
        {
            var connectionString = configuration.GetConnectionString( "DefaultConnection" );
            if ( string.IsNullOrWhiteSpace( connectionString ) || environment.IsDevelopment() )
            {
                return connectionString;
            }

            var builder = new SqlConnectionStringBuilder( connectionString );
            builder.Remove( "User ID" );
            builder.Remove( "Password" );
            builder.Remove( "Integrated Security" );

            var clientId = configuration[ "AzureSql:ManagedIdentityClientId" ];
            if ( !string.IsNullOrWhiteSpace( clientId ) )
            {
                builder.UserID = clientId;
            }

            builder.Authentication = SqlAuthenticationMethod.ActiveDirectoryManagedIdentity;
            return builder.ConnectionString;
        }
    }
}
