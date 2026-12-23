using IdentityServer4.EntityFramework;
using IdentityServer4.EntityFramework.DbContexts;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Threading.Tasks;
using WarriorsGuild.Data.Models;

namespace WarriorsGuild.DataAccess
{
    public interface IGuildDataServices
    {
        void AddGuildData( IServiceCollection services, string connectionString );
        IdentityBuilder AddGuildIdentityStores( IdentityBuilder builder );
        IDataProtectionBuilder PersistGuildDataProtectionKeys( IDataProtectionBuilder builder );
        void ConfigureOperationalStore( IdentityServer4.EntityFramework.Options.OperationalStoreOptions options, string connectionString );
        Microsoft.Extensions.DependencyInjection.IIdentityServerBuilder AddGuildOperationalStore( Microsoft.Extensions.DependencyInjection.IIdentityServerBuilder builder, string connectionString );
    }

    public class GuildDataServices : IGuildDataServices
    {
        public void AddGuildData( IServiceCollection services, string connectionString )
        {
            services.AddDbContext<ApplicationDbContext>( options =>
                ConfigureSqlServer( options, connectionString ) );
            services.AddScoped<IGuildDbContext, ApplicationDbContext>();
            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.AddScoped<IQueryableExecutor, QueryableExecutor>();
        }

        public IdentityBuilder AddGuildIdentityStores( IdentityBuilder builder )
        {
            return builder.AddEntityFrameworkStores<ApplicationDbContext>();
        }

        public IDataProtectionBuilder PersistGuildDataProtectionKeys( IDataProtectionBuilder builder )
        {
            return builder.PersistKeysToDbContext<ApplicationDbContext>();
        }

        public void ConfigureOperationalStore( IdentityServer4.EntityFramework.Options.OperationalStoreOptions options, string connectionString )
        {
            options.ConfigureDbContext = builder => ConfigureSqlServer( builder, connectionString );
            options.EnableTokenCleanup = true;
        }

        private void ConfigureSqlServer( DbContextOptionsBuilder builder, string connectionString )
        {
            builder.UseSqlServer( connectionString, sql =>
            {
                sql.MigrationsAssembly( "WarriorsGuild.Data" );
                sql.EnableRetryOnFailure();
            } );
        }

        public Microsoft.Extensions.DependencyInjection.IIdentityServerBuilder AddGuildOperationalStore( Microsoft.Extensions.DependencyInjection.IIdentityServerBuilder builder, string connectionString )
        {
            return builder.AddOperationalStore( options => ConfigureOperationalStore( options, connectionString ) );
        }
    }

    public interface IGuildDatabaseMigrator
    {
        Task MigrateAsync();
        void Migrate();
    }

    public class GuildDatabaseMigrator : IGuildDatabaseMigrator
    {
        private readonly ApplicationDbContext _applicationDbContext;
        private readonly PersistedGrantDbContext _persistedGrantDbContext;

        public GuildDatabaseMigrator( ApplicationDbContext applicationDbContext, PersistedGrantDbContext persistedGrantDbContext )
        {
            _applicationDbContext = applicationDbContext;
            _persistedGrantDbContext = persistedGrantDbContext;
        }

        public void Migrate()
        {
            _applicationDbContext.Database.Migrate();
            _persistedGrantDbContext.Database.Migrate();
        }

        public async Task MigrateAsync()
        {
            await _applicationDbContext.Database.MigrateAsync().ConfigureAwait( false );
            await _persistedGrantDbContext.Database.MigrateAsync().ConfigureAwait( false );
        }
    }
}
