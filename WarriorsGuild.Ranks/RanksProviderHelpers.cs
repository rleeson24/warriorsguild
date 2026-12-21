using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace WarriorsGuild.Ranks
{
    public interface IRanksProviderHelpers
    {
        Task<int> GetTotalCompletedPercent( Guid rankId, Guid userIdForStatuses, CancellationToken cancellationToken );
        Task<bool> AllAssociatedRingsAndCrossesAreCompletedAndApprovedAsync( Guid rankId, IEnumerable<Guid> requirementIds, Guid approvalRecordUserId, CancellationToken cancellationToken );
        Task<bool> AllPreviousRanksComplete( Guid rankId, Guid userId, CancellationToken cancellationToken );
    }
    public class RanksProviderHelpers : IRanksProviderHelpers
    {
        private IRankRepository _repo { get; }

        public RanksProviderHelpers( IRankRepository repo )
        {
            _repo = repo;
        }

        public Task<int> GetTotalCompletedPercent( Guid rankId, Guid userIdForStatuses, CancellationToken cancellationToken )
            => _repo.GetTotalCompletedPercentAsync( rankId, userIdForStatuses, cancellationToken );

        public Task<bool> AllAssociatedRingsAndCrossesAreCompletedAndApprovedAsync( Guid rankId, IEnumerable<Guid> requirementIds, Guid approvalRecordUserId, CancellationToken cancellationToken )
            => _repo.AllAssociatedRingsAndCrossesAreCompletedAndApprovedAsync( rankId, requirementIds, approvalRecordUserId, cancellationToken );

        public Task<bool> AllPreviousRanksComplete( Guid rankId, Guid userId, CancellationToken cancellationToken )
            => _repo.AllPreviousRanksCompleteAsync( rankId, userId, cancellationToken );
    }
}
