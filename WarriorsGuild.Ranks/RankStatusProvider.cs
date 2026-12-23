using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Data.Models.Ranks;
using WarriorsGuild.Data.Models.Ranks.Status;
using WarriorsGuild.DataAccess;
using WarriorsGuild.DataAccess.Models;
using WarriorsGuild.Helpers.Utilities;
using WarriorsGuild.Models;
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
        private IProofOfCompletionRepository _proofRepo { get; }
        private IQueryableExecutor _queries { get; }

        public RankStatusProvider( IUnitOfWork uow, IRankRepository repo, IProofOfCompletionRepository proofRepo, IQueryableExecutor queries, IRankMapper rankMapper, IDateTimeProvider dateTimeProvider, IRanksProviderHelpers rpHelpers,
                            IBlobProvider fileProvider )
        {
            _uow = uow;
            _rankMapper = rankMapper;
            _fileProvider = fileProvider;
            RpHelpers = rpHelpers;
            _dateTimeProvider = dateTimeProvider;
            _repo = repo;
            _proofRepo = proofRepo;
            _queries = queries;
        }

        public async Task<IEnumerable<RankStatus>> RankStatuses( CancellationToken cancellationToken )
        {
            return await _queries.ToArrayAsync( _repo.RankStatuses, cancellationToken );
        }

        public async Task<IEnumerable<RankStatus>> GetStatusesAsync( Guid rankId, Guid userId, CancellationToken cancellationToken )
        {
            return await _queries.ToArrayAsync( _repo.RankStatuses.Where( rs => rs.RankId == rankId && rs.UserId == userId && !rs.RecalledByWarriorTs.HasValue && !rs.ReturnedTs.HasValue ), cancellationToken );
        }

        public async Task<RecordCompletionResponse> RecordCompletionAsync( RankStatusUpdateModel rankForStatus, Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            var response = new RecordCompletionResponse();

            if ( await RpHelpers.AllPreviousRanksComplete( rankForStatus.RankId, userIdForStatuses, cancellationToken ) )
            {
                var ss = await _queries.FirstOrDefaultAsync( _repo.RankStatuses.Where( rs => rs.RankId == rankForStatus.RankId
                                                             && rs.RankRequirementId == rankForStatus.RankRequirementId
                                                             && rs.UserId == userIdForStatuses && !rs.RecalledByWarriorTs.HasValue && !rs.ReturnedTs.HasValue ), cancellationToken );

                if ( ss == null )
                {
                    var approvalrecord = await _queries.FirstOrDefaultAsync( _repo.RankApprovals.Where( ra => ra.UserId == userIdForStatuses && ra.RankId == rankForStatus.RankId && !ra.RecalledByWarriorTs.HasValue && !ra.ReturnedTs.HasValue )
                        .OrderByDescending( r => r.CompletedAt ), cancellationToken );
                    var percentApproved = approvalrecord?.PercentComplete ?? 0;
                    if ( approvalrecord == null || approvalrecord.ApprovedAt.HasValue )
                    {
                        int totalCompleted = await RpHelpers.GetTotalCompletedPercent( rankForStatus.RankId, userIdForStatuses, cancellationToken );
                        if ( totalCompleted - percentApproved < 33 )
                        {
                            var statusToSave = _rankMapper.CreateRankStatus( rankForStatus.RankId, rankForStatus.RankRequirementId, warriorCompletedTs: _dateTimeProvider.GetCurrentDateTime(), null, userIdForStatuses );
                            response.Status = statusToSave;
                            _repo.Add( statusToSave );
                            await _uow.SaveChangesAsync( cancellationToken );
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

        public async Task<RecordCompletionResponse> DeleteRankStatusAsync( RankStatusUpdateModel rankForStatus, Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            var response = new RecordCompletionResponse();
            var rankStatus = await _queries.FirstOrDefaultAsync( _repo.RankStatuses.Where( rs => rs.RankId == rankForStatus.RankId && rs.RankRequirementId == rankForStatus.RankRequirementId && rs.UserId == userIdForStatuses && !rs.RecalledByWarriorTs.HasValue && !rs.ReturnedTs.HasValue ), cancellationToken );
            if ( rankStatus == null )
            {
                response.Error = "The given requirement is not marked as complete";
                return response;
            }
            if ( rankStatus.GuardianCompleted.HasValue )
            {
                response.Error = "This requirement completion cannot be undone because it has already been approved";
                return response;
            }
            rankStatus.RecalledByWarriorTs = _dateTimeProvider.GetCurrentDateTime();
            _repo.Update( rankStatus );
            var pocToDelete = await _queries.ToArrayAsync( _proofRepo.Attachments.Where( a => a.RequirementId == rankForStatus.RankRequirementId && a.UserId == userIdForStatuses ), cancellationToken );
            foreach ( var p in pocToDelete )
            {
                _proofRepo.SetDeleted( p );
            }
            var crossesToDelete = await _queries.ToArrayAsync( _repo.RankStatusCrosses.Where( c => c.RankId == rankForStatus.RankId
                                                                        && c.RankRequirementId == rankForStatus.RankRequirementId
                                                                        && c.UserId == userIdForStatuses ), cancellationToken );
            foreach ( var c in crossesToDelete )
            {
                _repo.Remove( c );
            }
            var ringsToDelete = await _queries.ToArrayAsync( _repo.RankStatusRings.Where( c => c.RankId == rankForStatus.RankId
                                                                        && c.RankRequirementId == rankForStatus.RankRequirementId
                                                                        && c.UserId == userIdForStatuses ), cancellationToken );
            foreach ( var c in ringsToDelete )
            {
                _repo.Remove( c );
            }
            await _uow.SaveChangesAsync( cancellationToken );
            response.Success = true;
            return response;
        }

        public async Task<RankStatus> PostRankStatusAsync( RankStatus rankStatus, CancellationToken cancellationToken )
        {
            _repo.Add( rankStatus );
            await _uow.SaveChangesAsync( cancellationToken );
            return rankStatus;
        }

        public async Task<FileUploadResult> UploadProofOfCompletionAsync( string attachmentId, string fileExtension, byte[] file, string mediaType, CancellationToken cancellationToken )
        {
            return await _fileProvider.UploadFileAsync( WarriorsGuildFileType.ProofOfCompletion, file, attachmentId.ToString(), mediaType, cancellationToken );
        }

        public Task<ProofOfCompletionAttachment> GetProofOfCompletionAttachmentByIdAsync( Guid attachmentId, CancellationToken cancellationToken )
        {
            return _queries.SingleOrDefaultAsync( _proofRepo.Attachments.Where( a => a.Id == attachmentId ), cancellationToken );
        }

        public async Task SaveProofOfCompletionOneUseFileKeyAsync( Guid attachmentId, Guid fileKey, CancellationToken cancellationToken )
        {
            _proofRepo.Add( new SingleUseFileDownloadKey() { AttachmentId = attachmentId, Key = fileKey } );
            await _uow.SaveChangesAsync( cancellationToken );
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
            _proofRepo.Add( entity );
            await _uow.SaveChangesAsync( cancellationToken );
            return entity.Id;
        }

        public async Task<FileDetail> GetProofOfCompletionAsync( Guid oneUseFileKey, CancellationToken cancellationToken )
        {
            var attachment = await _queries.SingleOrDefaultAsync( _proofRepo.Attachments
                .Where( poca => _proofRepo.DownloadKeys.Any( a => a.Key == oneUseFileKey && a.AttachmentId == poca.Id ) ), cancellationToken );
            if ( attachment == null )
                return null;
            var keyObject = await _proofRepo.FindKeyAsync( oneUseFileKey, cancellationToken );
            _proofRepo.Remove( keyObject );
            await _uow.SaveChangesAsync( cancellationToken );
            var filePath = await _fileProvider.DownloadFile( WarriorsGuildFileType.ProofOfCompletion, attachment.StorageKey, cancellationToken );
            return new FileDetail( filePath.FilePathToServe, oneUseFileKey + attachment.FileExtension, filePath.ContentType );
        }

        public async Task<IEnumerable<MinimalCrossDetail>> GetCrossesForRankStatus( Guid rankId, Guid requirementId, Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            return await _queries.ToArrayAsync( _repo.RankCrossesWithCross.Where( r => r.RankId == rankId && r.RankRequirementId == requirementId )
                                                .Select( r => new MinimalCrossDetail()
                                                {
                                                    Id = r.CrossId,
                                                    Name = r.Cross.Name,
                                                    ImageUploaded = r.Cross.ImageUploaded,
                                                    ImageExtension = r.Cross.ImageExtension
                                                } ), cancellationToken );
        }

        public async Task<IEnumerable<MinimalGoalDetail>> GetAttachmentsForRankStatus( Guid requirementId, Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            return await _queries.ToArrayAsync( _proofRepo.Attachments.Where( r => r.RequirementId == requirementId && r.UserId == userIdForStatuses )
                .Select( r => new MinimalAttachmentDetail() { Id = r.Id } ), cancellationToken );
        }

        public async Task<IEnumerable<MinimalRingDetail>> GetRingsForRankStatus( Guid rankId, Guid requirementId, Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            return await _queries.ToArrayAsync( _repo.RankStatusRingsWithRing
                .Where( r => r.RankId == rankId && r.RankRequirementId == requirementId && r.UserId == userIdForStatuses )
                .Select( r => new MinimalRingDetail()
                {
                    Id = r.RingId,
                    Name = r.Ring.Name,
                    ImageUploaded = r.Ring.ImageUploaded,
                    ImageExtension = r.Ring.ImageExtension
                } ), cancellationToken );
        }
    }
}
