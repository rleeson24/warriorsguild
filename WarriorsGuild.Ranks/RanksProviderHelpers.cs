using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.DataAccess;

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
        private IQueryableExecutor _queries { get; }

        public RanksProviderHelpers( IRankRepository repo, IQueryableExecutor queries )
        {
            _repo = repo;
            _queries = queries;
        }

        public async Task<int> GetTotalCompletedPercent( Guid rankId, Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            var requirements = await _queries.ToArrayAsync( _repo.RankRequirements.Where( r => r.RankId == rankId ).Select( r => new { Id = r.Id.ToString(), r.Weight } ), cancellationToken );
            var statusEntries = await _queries.ToArrayAsync( _repo.RankStatuses.Where( rs => rs.RankId == rankId && rs.UserId == userIdForStatuses && !rs.RecalledByWarriorTs.HasValue && !rs.ReturnedTs.HasValue ), cancellationToken );

            var fullQuery = requirements.Join( statusEntries.Select( r => r.RankRequirementId.ToString() ), r => r.Id.ToLower(), s => s, ( r, s ) => r.Weight );
            return fullQuery.Sum();
        }

        public async Task<bool> AllAssociatedRingsAndCrossesAreCompletedAndApprovedAsync( Guid rankId, IEnumerable<Guid> requirementIds, Guid approvalRecordUserId, CancellationToken cancellationToken )
        {
            var reqs = await _queries.ToArrayAsync( _repo.RankRequirements.Where( rr => rr.RankId == rankId && requirementIds.Contains( rr.Id ) ), cancellationToken );
            var selectedRingsAreApproved = true;
            var selectedCrossesAreApproved = true;
            foreach ( var req in reqs )
            {
                if ( req.RequireRing )
                {
                    if ( !req.RequiredRingCount.HasValue )
                    {
                        selectedRingsAreApproved = false;
                    }
                    else
                    {
                        int approvedAssociatedRingsCount = await _queries.CountAsync( _repo.RankStatusRings.Where( r => r.RankId == req.RankId
                                                           && r.RankRequirementId == req.Id
                                                           && r.UserId == approvalRecordUserId
                                                           && _repo.RingApprovals.Any( ra => ra.RingId == r.RingId && ra.UserId == approvalRecordUserId && ra.ApprovedAt.HasValue && !ra.ReturnedTs.HasValue && !ra.RecalledByWarriorTs.HasValue ) ), cancellationToken );
                        selectedRingsAreApproved = approvedAssociatedRingsCount == req.RequiredRingCount.Value;
                    }
                }
                if ( req.RequireCross )
                {
                    if ( !req.RequiredCrossCount.HasValue )
                    {
                        selectedCrossesAreApproved = false;
                    }
                    else
                    {
                        var approvedAssociatedCrossesCount = await _queries.CountAsync( _repo.RankStatusCrosses.Where( r => r.RankId == req.RankId
                                                                    && r.RankRequirementId == req.Id
                                                                    && r.UserId == approvalRecordUserId
                                                                    && _repo.CrossApprovals.Any( ra => ra.CrossId == r.CrossId && ra.UserId == approvalRecordUserId && !ra.DayId.HasValue && ra.ApprovedAt.HasValue && !ra.ReturnedTs.HasValue && !ra.RecalledByWarriorTs.HasValue ) ), cancellationToken );
                        selectedCrossesAreApproved = approvedAssociatedCrossesCount == req.RequiredCrossCount.Value;
                    }
                }
                if ( !selectedCrossesAreApproved || !selectedRingsAreApproved )
                {
                    break;
                }
            }
            return selectedCrossesAreApproved && selectedRingsAreApproved;
        }

        public async Task<bool> AllPreviousRanksComplete( Guid rankId, Guid userId, CancellationToken cancellationToken )
        {
            var rankForStatus = await _queries.FirstOrDefaultAsync( _repo.Ranks.Where( r => r.Id == rankId ), cancellationToken );
            var previousRankIds = await _queries.ToArrayAsync( _repo.Ranks.Where( r => r.Index < rankForStatus.Index ).Select( r => r.Id ), cancellationToken );
            var approvals = await _queries.CountAsync( _repo.RankApprovals.Where( r => previousRankIds.Contains( r.RankId ) && r.UserId == userId && r.ApprovedAt.HasValue && r.PercentComplete == 100 ).Select( r => r.RankId ).Distinct(), cancellationToken );
            return approvals == previousRankIds.Count();
        }
    }
}
