using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Data.Models.Ranks;
using WarriorsGuild.Data.Models.Ranks.Status;
using WarriorsGuild.Ranks.ViewModels;

namespace WarriorsGuild.Ranks
{
    public interface IRankApprovalsProvider
    {
        Task<IEnumerable<PendingApprovalDetail>> AllApprovalsForRank( Guid rankId, Guid userIdForStatuses, CancellationToken cancellationToken );
        Task<RecordCompletionResponse> ApproveProgressAsync( Guid approvalRecordId, Guid currentUserId, CancellationToken cancellationToken );
        Task<IEnumerable<PendingApprovalDetail>> GetPendingApprovalsAsync( Guid userId, CancellationToken cancellationToken );
        Task<IEnumerable<Guid>> GetWarriorIdsWithPendingApprovalsAsync( IEnumerable<Guid> warriorIds, CancellationToken cancellationToken );
        Task MarkGuardianReviewedAsync( RankStatus existingChild, CancellationToken cancellationToken );
        Task NotifyGuardiansOfRequestForPromotion( Rank rank, int totalCompleted, Guid userIdForStatuses, CancellationToken cancellationToken );
        Task RecallAsync( Guid approvalRecordId, Guid userId, CancellationToken cancellationToken );
        Task<bool> ReturnAsync( Guid approvalRecordId, Guid userId, string userReason, CancellationToken cancellationToken );
        Task<RecordCompletionResponse> SubmitForApprovalAsync( Guid rankId, Guid userIdForStatuses, CancellationToken cancellationToken );
    }
}
