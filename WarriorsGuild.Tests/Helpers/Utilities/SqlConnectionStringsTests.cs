using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Moq;
using NUnit.Framework;
using System.Collections.Generic;
using WarriorsGuild.Helpers.Utilities;

namespace WarriorsGuild.Tests.Helpers.Utilities
{
    [TestFixture]
    public class SqlConnectionStringsTests
    {
        private const string SqlPasswordConnection =
            "Server=tcp:warriorsguildsql.database.windows.net,1433;Initial Catalog=WarriorsGuild;User ID=app;Password=sql-password;Encrypt=True;";

        [Test]
        public void GetDefaultConnection_Development_KeepsSqlPassword()
        {
            var result = SqlConnectionStrings.GetDefaultConnection( ConfigurationWith( SqlPasswordConnection ), EnvironmentNamed( "Development" ) );

            StringAssert.Contains( "sql-password", result );
            StringAssert.DoesNotContain( "ActiveDirectoryManagedIdentity", result );
        }

        [Test]
        public void GetDefaultConnection_Staging_UsesManagedIdentity()
        {
            var result = SqlConnectionStrings.GetDefaultConnection( ConfigurationWith( SqlPasswordConnection ), EnvironmentNamed( "Staging" ) );

            StringAssert.Contains( "ActiveDirectoryManagedIdentity", result );
            StringAssert.Contains( "warriorsguildsql.database.windows.net", result );
            StringAssert.Contains( "WarriorsGuild", result );
            StringAssert.DoesNotContain( "sql-password", result );
            StringAssert.DoesNotContain( "User ID", result );
        }

        [Test]
        public void GetDefaultConnection_Production_UsesManagedIdentityClientId()
        {
            var configuration = ConfigurationWith( SqlPasswordConnection, "11111111-1111-1111-1111-111111111111" );
            var result = SqlConnectionStrings.GetDefaultConnection( configuration, EnvironmentNamed( "Production" ) );

            StringAssert.Contains( "ActiveDirectoryManagedIdentity", result );
            StringAssert.Contains( "11111111-1111-1111-1111-111111111111", result );
            StringAssert.DoesNotContain( "sql-password", result );
        }

        private static IConfiguration ConfigurationWith( string connectionString, string clientId = null )
        {
            var values = new Dictionary<string, string>
            {
                [ "ConnectionStrings:DefaultConnection" ] = connectionString
            };
            if ( clientId != null )
            {
                values[ "AzureSql:ManagedIdentityClientId" ] = clientId;
            }

            return new ConfigurationBuilder().AddInMemoryCollection( values ).Build();
        }

        private static IHostEnvironment EnvironmentNamed( string name )
        {
            var environment = new Mock<IHostEnvironment>();
            environment.Setup( e => e.EnvironmentName ).Returns( name );
            return environment.Object;
        }
    }
}
