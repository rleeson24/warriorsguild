using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Data.Models.Ranks;
using WarriorsGuild.Data.Models.Ranks.Status;
using WarriorsGuild.DataAccess;
using WarriorsGuild.DataAccess.Models;
using WarriorsGuild.Email;
using WarriorsGuild.Helpers.Utilities;
using WarriorsGuild.Models;
using WarriorsGuild.Providers;
using WarriorsGuild.Ranks.Mappers;
using WarriorsGuild.Ranks.Models.Status;
using WarriorsGuild.Storage;
using WarriorsGuild.Storage.Models;

namespace WarriorsGuild.Ranks
{
    public class RankStatusProvider : IRankStatusProvider
    {
        private IRankMapper _rankMapper { get; }
        private IBlobProvider _fileProvider { get; }
        private IRanksProviderHelpers RpHelpers { get; }
        private IDateTimeProvider _dateTimeProvider { get; }
        private IUnitOfWork _uow { get; }
        private IRankRepository _repo { get; }

        public RankStatusProvider( IUnitOfWork uow, IRankRepository repo, IRankMapper rankMapper, IDateTimeProvider dateTimeProvider, IRanksProviderHelpers rpHelpers,
                            IBlobProvider fileProvider )
        {
            _uow = uow;
            _rankMapper = rankMapper;
            _fileProvider = fileProvider;
            RpHelpers = rpHelpers;
            _dateTimeProvider = dateTimeProvider;
            _repo = repo;
        }
        public IQueryable<RankStatus> RankStatuses()
        {
            return _repo.RankStatuses();
        }

        public async Task<IEnumerable<RankStatus>> GetStatusesAsync( Guid rankId, Guid userId, CancellationToken cancellationToken )
        {
            return await _repo.RankStatuses().Where( rs => rs.RankId == rankId && rs.UserId == userId && !rs.RecalledByWarriorTs.HasValue && !rs.ReturnedTs.HasValue ).ToArrayAsync( cancellationToken );
        }

        public async Task<RecordCompletionResponse> RecordCompletionAsync( RankStatusUpdateModel rankForStatus, Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            var response = new RecordCompletionResponse();

            if ( await RpHelpers.AllPreviousRanksComplete( rankForStatus.RankId, userIdForStatuses, cancellationToken ) )
            {
                var ss = await _repo.GetRequirementStatusAsync( rankForStatus.RankId, rankForStatus.RankRequirementId, userIdForStatuses, cancellationToken );

                if ( ss == null )
                {
                    var approvalrecord = await _repo.GetLatestPendingOrApprovedRankApprovalAsync( rankForStatus.RankId, userIdForStatuses, cancellationToken );
                    var percentApproved = approvalrecord?.PercentComplete ?? 0;
                    if ( approvalrecord == null || approvalrecord.ApprovedAt.HasValue )
                    {
                        int totalCompleted = await RpHelpers.GetTotalCompletedPercent( rankForStatus.RankId, userIdForStatuses, cancellationToken );
                        if ( totalCompleted - percentApproved < 33 )
                        {
                            var statusToSave = _rankMapper.CreateRankStatus( rankForStatus.RankId, rankForStatus.RankRequirementId, warriorCompletedTs: _dateTimeProvider.GetCurrentDateTime(), null, userIdForStatuses );
                            response.Status = statusToSave;
                            await _repo.PostRankStatusAsync( statusToSave, cancellationToken );
                            response.Success = true;
                        }
                        else
                        {
                            response.Success = false;
                            response.Error = "You cannot complete any more requirements until you are promoted.  Request promotion to continue on your path.";
                        }
                    }
                    else
                    {
                        response.Success = false;
                        response.Error = "There is currently a pending approval record.  Your Guardian must approve it before you can continue.";
                    }
                }
                else
                {
                    response.Success = false;
                    response.Error = "You have already completed this requirement.";
                }
            }
            else
            {
                response.Success = false;
                response.Error = "You must complete the Ranks in order.";
            }

            return response;
        }

        public Task<RecordCompletionResponse> DeleteRankStatusAsync( RankStatusUpdateModel rankForStatus, Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            return _repo.DeleteRankStatusWithRelatedAsync( rankForStatus, userIdForStatuses, cancellationToken );
        }

        public async Task<RankStatus> PostRankStatusAsync( RankStatus rankStatus, CancellationToken cancellationToken )
        {
            _repo.AddStatusEntry( rankStatus );
            await _uow.SaveChangesAsync( cancellationToken );
            return rankStatus;
        }

        public async Task<FileUploadResult> UploadProofOfCompletionAsync( string attachmentId, string fileExtension, byte[] file, string mediaType, CancellationToken cancellationToken )
        {
            return await _fileProvider.UploadFileAsync( WarriorsGuildFileType.ProofOfCompletion, file, attachmentId.ToString(), mediaType, cancellationToken );
        }

        public Task<ProofOfCompletionAttachment> GetProofOfCompletionAttachmentByIdAsync( Guid attachmentId, CancellationToken cancellationToken )
        {
            return _repo.GetProofOfCompletionAttachmentByIdAsync( attachmentId, cancellationToken );
        }

        public Task SaveProofOfCompletionOneUseFileKeyAsync( Guid attachmentId, Guid fileKey, CancellationToken cancellationToken )
        {
            return _repo.SaveProofOfCompletionOneUseFileKeyAsync( attachmentId, fileKey, cancellationToken );
        }

        public async Task<Guid> RecordProofOfCompletionDocumentAsync( Guid reqId, Guid userId, string fileName, string extension, CancellationToken cancellationToken )
        {
            var entity = new ProofOfCompletionAttachment()
            {
                RequirementId = reqId,
                StorageKey = fileName,
                FileExtension = extension,
                UserId = userId
            };
            return await _repo.AddProofOfCompletionAttachmentAsync( entity, cancellationToken );
        }

        public async Task<FileDetail> GetProofOfCompletionAsync( Guid oneUseFileKey, CancellationToken cancellationToken )
        {
            var attachment = await _repo.GetAndConsumeProofOfCompletionByFileKeyAsync( oneUseFileKey, cancellationToken );
            if ( attachment == null )
                return null;
            var filePath = await _fileProvider.DownloadFile( WarriorsGuildFileType.ProofOfCompletion, attachment.StorageKey, cancellationToken );
            return new FileDetail( filePath.FilePathToServe, oneUseFileKey + attachment.FileExtension, filePath.ContentType );
        }

        public Task<IEnumerable<MinimalCrossDetail>> GetCrossesForRankStatus( Guid rankId, Guid requirementId, Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            return _repo.GetCrossesForRankStatusAsync( rankId, requirementId, cancellationToken );
        }

        public Task<IEnumerable<MinimalGoalDetail>> GetAttachmentsForRankStatus( Guid requirementId, Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            return _repo.GetAttachmentsForRankStatusAsync( requirementId, userIdForStatuses, cancellationToken );
        }

        public Task<IEnumerable<MinimalRingDetail>> GetRingsForRankStatus( Guid rankId, Guid requirementId, Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            return _repo.GetRingsForRankStatusAsync( rankId, requirementId, userIdForStatuses, cancellationToken );
        }
    }
}
