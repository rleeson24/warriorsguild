using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Data.Models.Ranks;
using WarriorsGuild.Data.Models.Ranks.Status;
using WarriorsGuild.DataAccess.Models;
using WarriorsGuild.Models;
using WarriorsGuild.Ranks.Models.Status;
using WarriorsGuild.Storage.Models;

namespace WarriorsGuild.Ranks
{
    public interface IRankStatusProvider
    {
        Task<RecordCompletionResponse> DeleteRankStatusAsync( RankStatusUpdateModel rankForStatus, Guid userIdForStatuses, CancellationToken cancellationToken );
        Task<IEnumerable<MinimalGoalDetail>> GetAttachmentsForRankStatus( Guid requirementId, Guid userIdForStatuses, CancellationToken cancellationToken );
        Task<IEnumerable<MinimalCrossDetail>> GetCrossesForRankStatus( Guid rankId, Guid requirementId, Guid userIdForStatuses, CancellationToken cancellationToken );
        Task<FileDetail> GetProofOfCompletionAsync( Guid oneUseFileKey, CancellationToken cancellationToken );
        Task<ProofOfCompletionAttachment> GetProofOfCompletionAttachmentByIdAsync( Guid attachmentId, CancellationToken cancellationToken );
        Task<IEnumerable<MinimalRingDetail>> GetRingsForRankStatus( Guid rankId, Guid requirementId, Guid userIdForStatuses, CancellationToken cancellationToken );
        Task<IEnumerable<RankStatus>> GetStatusesAsync( Guid rankId, Guid userId, CancellationToken cancellationToken );
        Task<RankStatus> PostRankStatusAsync( RankStatus rankStatus, CancellationToken cancellationToken );
        Task<IEnumerable<RankStatus>> RankStatuses( CancellationToken cancellationToken );
        Task<RecordCompletionResponse> RecordCompletionAsync( RankStatusUpdateModel rankForStatus, Guid userIdForStatuses, CancellationToken cancellationToken );
        Task<Guid> RecordProofOfCompletionDocumentAsync( Guid reqId, Guid userId, string fileName, string extension, CancellationToken cancellationToken );
        Task SaveProofOfCompletionOneUseFileKeyAsync( Guid attachmentId, Guid fileKey, CancellationToken cancellationToken );
        Task<FileUploadResult> UploadProofOfCompletionAsync( string attachmentId, string fileExtension, byte[] file, string mediaType, CancellationToken cancellationToken );
    }
}
