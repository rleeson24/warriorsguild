using WarriorsGuild.Data.Models;
using WarriorsGuild.DataAccess;
using WarriorsGuild.Helpers.Utilities;

namespace WarriorsGuild.Providers
{
    public interface IGuardianIntroProvider
    {
        Task<bool> GuardianHasWatchedIntroVideo( Guid guid, CancellationToken cancellationToken );
        Task ConfirmVideoWatched( Guid userId, CancellationToken cancellationToken );
    }

    public class GuardianIntroProvider : IGuardianIntroProvider
    {
        private readonly ICovenantRepository _covenantRepository;
        private readonly IQueryableExecutor _queries;
        private readonly IUnitOfWork _uow;
        private readonly IDateTimeProvider _dateTimeProvider;

        public GuardianIntroProvider( ICovenantRepository covenantRepository, IQueryableExecutor queries, IUnitOfWork uow, IDateTimeProvider dateTimeProvider )
        {
            _covenantRepository = covenantRepository;
            _queries = queries;
            _uow = uow;
            _dateTimeProvider = dateTimeProvider;
        }

        public async Task<bool> GuardianHasWatchedIntroVideo( Guid userId, CancellationToken cancellationToken )
        {
            return await _queries.SingleOrDefaultAsync( _covenantRepository.SignedCovenants.Where( sc => sc.SignedBy == userId ), cancellationToken ) != null;
        }

        public async Task ConfirmVideoWatched( Guid userId, CancellationToken cancellationToken )
        {
            if ( await _queries.SingleOrDefaultAsync( _covenantRepository.SignedCovenants.Where( s => s.SignedBy == userId ), cancellationToken ) == null )
            {
                _covenantRepository.Add( new SignedCovenant() { SignedAt = _dateTimeProvider.GetCurrentDateTime(), SignedBy = userId } );
                await _uow.SaveChangesAsync( cancellationToken );
            }
        }
    }
}
