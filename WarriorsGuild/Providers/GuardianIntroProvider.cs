using Microsoft.EntityFrameworkCore;
using WarriorsGuild.Data.Models;
using WarriorsGuild.DataAccess;

namespace WarriorsGuild.Providers
{
    public interface IGuardianIntroProvider
    {
        Task<bool> GuardianHasWatchedIntroVideo( Guid guid, CancellationToken cancellationToken );
        Task ConfirmVideoWatched( Guid userId, CancellationToken cancellationToken );
    }

    public class GuardianIntroProvider : IGuardianIntroProvider
    {
        private readonly IGuildDbContext _dbContext;

        public GuardianIntroProvider( IGuildDbContext dbContext )
        {
            this._dbContext = dbContext;
        }

        public async Task<bool> GuardianHasWatchedIntroVideo( Guid userId, CancellationToken cancellationToken )
        {
            return await _dbContext.SignedCovenants.AsNoTracking().SingleOrDefaultAsync( sc => sc.SignedBy == userId, cancellationToken ) != null;
        }

        public async Task ConfirmVideoWatched( Guid userId, CancellationToken cancellationToken )
        {
            if ( _dbContext.SignedCovenants.AsNoTracking().SingleOrDefault( s => s.SignedBy == userId ) == null )
            {
                _dbContext.SignedCovenants.Add( new SignedCovenant() { SignedAt = DateTime.UtcNow, SignedBy = userId } );
                await _dbContext.SaveChangesAsync( cancellationToken );
            }
        }
    }
}
