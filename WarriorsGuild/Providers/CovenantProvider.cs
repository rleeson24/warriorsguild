using WarriorsGuild.Data.Models;
using WarriorsGuild.Data.Models.Ranks.Status;
using WarriorsGuild.DataAccess;
using WarriorsGuild.Helpers.Utilities;

namespace WarriorsGuild.Providers
{
    public interface ICovenantProvider
    {
        Task<bool> ContractHasBeenSigned( Guid userId, CancellationToken cancellationToken );
        Task SignCovenant( Guid userId, string name, CancellationToken cancellationToken );
    }

    public class CovenantProvider : ICovenantProvider
    {
        private readonly ICovenantRepository _covenantRepository;
        private readonly IQueryableExecutor _queries;
        private readonly IUnitOfWork _uow;
        private readonly IDateTimeProvider _dateTimeProvider;

        public CovenantProvider( ICovenantRepository covenantRepository, IQueryableExecutor queries, IUnitOfWork uow, IDateTimeProvider dateTimeProvider )
        {
            _covenantRepository = covenantRepository;
            _queries = queries;
            _uow = uow;
            _dateTimeProvider = dateTimeProvider;
        }

        public async Task<bool> ContractHasBeenSigned( Guid userId, CancellationToken cancellationToken )
        {
            return await _queries.SingleOrDefaultAsync( _covenantRepository.SignedCovenants.Where( sc => sc.SignedBy == userId ), cancellationToken ) != null;
        }

        public async Task SignCovenant( Guid userId, string name, CancellationToken cancellationToken )
        {
            var covenantReq = await _queries.SingleOrDefaultAsync( _covenantRepository.RankRequirements.Where( rr => rr.ActionToComplete == "Read the Warrior's Guild Introduction and sign the Warriors Guild Covenant." ), cancellationToken );
            if ( covenantReq != null )
            {
                _covenantRepository.Add( new RankStatus() { UserId = userId, WarriorCompleted = _dateTimeProvider.GetCurrentDateTime(), RankId = covenantReq.RankId, RankRequirementId = covenantReq.Id } );
            }
            if ( await _queries.SingleOrDefaultAsync( _covenantRepository.SignedCovenants.Where( s => s.SignedBy == userId ), cancellationToken ) == null )
            {
                _covenantRepository.Add( new SignedCovenant() { SignedAt = _dateTimeProvider.GetCurrentDateTime(), SignedBy = userId } );
            }
            await _uow.SaveChangesAsync( cancellationToken );
        }
    }
}
