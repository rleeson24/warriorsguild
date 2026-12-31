using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Data.Models.Ranks;
using WarriorsGuild.Data.Models.Rings;
using WarriorsGuild.Data.Models.Rings.Status;
using WarriorsGuild.DataAccess;
using WarriorsGuild.DataAccess.Models;
using WarriorsGuild.Email;
using WarriorsGuild.Helpers.Utilities;
using WarriorsGuild.Models;
using WarriorsGuild.Providers;
using WarriorsGuild.Rings.Mappers;
using WarriorsGuild.Rings.Models.Status;
using WarriorsGuild.Rings.ViewModels;
using WarriorsGuild.Storage;
using WarriorsGuild.Storage.Models;

namespace WarriorsGuild.Rings
{
    public interface IRingsProvider
    {
        Task<Ring> GetAsync( Guid id, CancellationToken cancellationToken );
        Task<Ring> GetPublicAsync( CancellationToken cancellationToken );
        Task<Ring> DeleteRingAsync( Guid id, CancellationToken cancellationToken );
        Task<FileDetail> GetImage( Guid id, CancellationToken cancellationToken );
        Task<IEnumerable<Ring>> GetListAsync( Guid userIdForStatuses, CancellationToken cancellationToken );
        Task<Ring> AddAsync( Ring ring, CancellationToken cancellationToken );
        Task UpdateAsync( Guid id, Ring ring, CancellationToken cancellationToken );
        Task UpdateRequirementsAsync( Guid id, IEnumerable<RingRequirement> requirements, CancellationToken cancellationToken );
        Task<IEnumerable<Ring>> UpdateRingOrderAsync( IEnumerable<GoalIndexEntry> request, CancellationToken cancellationToken );
        Task UploadImageAsync( Guid ringId, string fileExtension, string localFileName, string mediaType, CancellationToken cancellationToken );

        Task<IEnumerable<RingStatus>> GetRingStatus( CancellationToken cancellationToken );
        Task<IEnumerable<RingStatus>> GetStatusesAsync( Guid ringId, Guid userId, CancellationToken cancellationToken );
        Task<RingStatus> GetRingStatusAsync( int id, CancellationToken cancellationToken );
        Task<RingStatus> PostRingStatusAsync( RingStatus ringStatus, CancellationToken cancellationToken );
        Task<DeleteRingStatusResponse> DeleteRingStatusAsync( RingStatusUpdateModel ringToUpdate, Guid userIdForStatuses, CancellationToken cancellationToken );
        Task<IEnumerable<Guid>> GetWarriorIdsWithPendingApprovalsAsync( IEnumerable<Guid> warriorIds, CancellationToken cancellationToken );
        Task PinAsync( Guid id, Guid userIdForStatuses, CancellationToken cancellationToken );
        Task UnpinAsync( Guid id, Guid userIdForStatuses, CancellationToken cancellationToken );
        Task<IEnumerable<Ring>> GetCompletedAsync( Guid userIdForStatuses, CancellationToken cancellationToken );
        Task<IEnumerable<RingRequirement>> GetRequirementsAsync( Guid id, CancellationToken cancellationToken );
        Task<RingRequirement> GetRequirementAsync( Guid ringId, Guid requirementId, CancellationToken cancellationToken );
        Task<IEnumerable<RingRequirementViewModel>> GetRequirementsWithStatusAsync( Guid ringId, Guid userId, CancellationToken cancellationToken );
        Task<IEnumerable<PendingApprovalDetail>> GetPendingApprovalsAsync( Guid userId, CancellationToken cancellationToken );
        Task<PendingApprovalDetail> GetPendingApprovalAsync( Guid userId, Guid ringId, CancellationToken cancellationToken );
        Task<RecordRingCompletionResponse> RecordCompletionAsync( RingStatusUpdateModel ringToUpdate, Guid userIdForStatuses, CancellationToken cancellationToken );
        Task<ApproveProgressResponse> ApproveProgressAsync( Guid approvalRecordId, Guid currentUserId, CancellationToken cancellationToken );
        Task ReturnAsync( Guid approvalRecordId, Guid userId, string userReason, CancellationToken cancellationToken );
        Task<RingSubmissionResult> SubmitForApprovalAsync( Guid guid, Guid ringId, CancellationToken cancellationToken );
        Task<IEnumerable<UnassignedRingViewModel>> GetUnassignedPendingOrApproved( Guid userIdForStatuses, CancellationToken cancellationToken );
        Task UploadGuideAsync( Guid crossId, string fileExtension, byte[] file, string mediaType, CancellationToken cancellationToken );
        Task<FileDetail> GetGuideAsync( Guid id, CancellationToken cancellationToken );
        Task<FileUploadResult> UploadProofOfCompletionAsync( string attachmentId, string fileExtension, byte[] file, string mediaType, CancellationToken cancellationToken );
        Task<Guid> RecordProofOfCompletionDocumentAsync( Guid requirementId, Guid userId, string fileName, string extension, CancellationToken cancellationToken );
        Task<FileDetail> GetProofOfCompletionAsync( Guid oneUseFileKey, CancellationToken cancellationToken );
        Task<IEnumerable<MinimalGoalDetail>> GetAttachmentsForRingStatusAsync( Guid id, Guid userIdGuid, CancellationToken cancellationToken );
        Task<ProofOfCompletionAttachment> GetProofOfCompletionAttachmentByIdAsync( Guid attachmentId, CancellationToken cancellationToken );
        Task SaveProofOfCompletionOneUseFileKeyAsync( Guid attachmentId, Guid fileKey, CancellationToken cancellationToken );
        Task<IEnumerable<PinnedRing>> GetPinnedRings( Guid userIdForStatuses, CancellationToken cancellationToken );
    }
    public class RingsProvider : IRingsProvider
    {
        private readonly IEmailProvider emailProvider;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private IRingRepository Repo { get; }
        private IProofOfCompletionRepository ProofRepo { get; }
        private IAccountRepository AccountRepo { get; }
        private IQueryableExecutor Queries { get; }
        private IUnitOfWork Uow { get; }
        public IRingMapper _ringMapper { get; }
        public IDateTimeProvider _dateTimeProvider { get; }
        public IUserProvider UserProvider { get; }
        public IBlobProvider FileProvider { get; }
        private ILogger<RingsProvider> Logger { get; }

        public RingsProvider( IRingRepository db, IProofOfCompletionRepository proofRepo, IAccountRepository accountRepo, IQueryableExecutor queries, IUnitOfWork uow, IRingMapper ringMapper, IDateTimeProvider dateTimeProvider, IUserProvider userProvider, IBlobProvider fileProvider, IEmailProvider emailProvider, IHttpContextAccessor httpContextAccessor, ILogger<RingsProvider> logger )
        {
            Repo = db;
            ProofRepo = proofRepo;
            AccountRepo = accountRepo;
            Queries = queries;
            Uow = uow;
            _ringMapper = ringMapper;
            _dateTimeProvider = dateTimeProvider;
            UserProvider = userProvider;
            FileProvider = fileProvider;
            this.emailProvider = emailProvider;
            _httpContextAccessor = httpContextAccessor;
            Logger = logger;
        }

        public async Task<IEnumerable<Ring>> GetListAsync( Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            var rings = await Queries.ToArrayAsync( Repo.Rings.OrderBy( r => r.Index ), cancellationToken );
            if ( userIdForStatuses == Guid.Empty )
            {
                return rings;
            }

            var pinnedIds = await Queries.ToArrayAsync( Repo.PinnedRings.Where( p => p.UserId == userIdForStatuses ).Select( p => p.RingId ), cancellationToken );
            var completedIds = await Queries.ToArrayAsync( Repo.RingApprovals.Where( ra => ra.UserId == userIdForStatuses && ra.ApprovedAt.HasValue ).Select( ra => ra.RingId ), cancellationToken );
            foreach ( var ring in rings )
            {
                ring.IsPinned = pinnedIds.Contains( ring.Id );
                ring.IsCompleted = completedIds.Contains( ring.Id );
            }

            return rings;
        }

        public async Task<Ring> GetPublicAsync( CancellationToken cancellationToken )
        {
            return await Queries.FirstOrDefaultAsync( Repo.Rings.OrderBy( r => r.Index ), cancellationToken );
        }

        public async Task<IEnumerable<Ring>> GetCompletedAsync( Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            return await Queries.ToArrayAsync( Repo.RingApprovalsWithRing.Where( ra => ra.ApprovedAt.HasValue && ra.UserId == userIdForStatuses ).Select( ra => ra.Ring ), cancellationToken );
        }

        public async Task<Ring> GetAsync( Guid id, CancellationToken cancellationToken )
        {
            return await Queries.FirstOrDefaultAsync( Repo.Rings.Where( r => r.Id == id ), cancellationToken );
        }

        public async Task<IEnumerable<RingRequirement>> GetRequirementsAsync( Guid id, CancellationToken cancellationToken )
        {
            return await Queries.ToArrayAsync( Repo.RingRequirements.Where( rr => rr.RingId == id ).OrderBy( rr => rr.Index ), cancellationToken );
        }

        public async Task<RingRequirement> GetRequirementAsync( Guid ringId, Guid requirementId, CancellationToken cancellationToken )
        {
            return await Queries.SingleOrDefaultAsync( Repo.RingRequirements.Where( rr => rr.RingId == ringId && rr.Id == requirementId ), cancellationToken );
        }

        public async Task UpdateAsync( Guid id, Ring ring, CancellationToken cancellationToken )
        {
            var existingParent = await Repo.FindRingAsync( id, cancellationToken );

            if ( existingParent != null )
            {
                existingParent.Name = ring.Name;
                existingParent.Description = ring.Description;
                existingParent.Type = ring.Type;
                Repo.Update( existingParent );
                await Uow.SaveChangesAsync( cancellationToken );
            }
        }

        public async Task UpdateRequirementsAsync( Guid id, IEnumerable<RingRequirement> requirements, CancellationToken cancellationToken )
        {
            var trackedRequirements = await Queries.ToListAsync( Repo.RingRequirements.Where( rr => rr.RingId == id ), cancellationToken );

            foreach ( var existingChild in trackedRequirements )
            {
                if ( !requirements.Any( c => c.Id == existingChild.Id ) )
                {
                    Repo.Remove( existingChild );
                }
            }

            foreach ( var childModel in requirements )
            {
                var existingChild = trackedRequirements
                    .Where( c => c.Id == childModel.Id )
                    .SingleOrDefault();

                if ( existingChild != null )
                {
                    existingChild.ActionToComplete = childModel.ActionToComplete;
                    existingChild.Index = childModel.Index;
                    existingChild.Weight = childModel.Weight;
                    Repo.Update( existingChild );
                }
                else
                {
                    Repo.Add( childModel );
                }
            }

            await Uow.SaveChangesAsync( cancellationToken );
        }

        public async Task<IEnumerable<PinnedRing>> GetPinnedRings( Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            var pinnedRings = await Queries.ToArrayAsync( (from p in Repo.PinnedRingsWithRing
                                                           join ringReq in Repo.RingRequirements on p.RingId equals ringReq.RingId into reqs
                                                           from ringReq in reqs.DefaultIfEmpty()
                                                           join status in Repo.RingStatuses.Where( a => a.UserId == userIdForStatuses && !a.RecalledByWarriorTs.HasValue && !a.ReturnedTs.HasValue ) on ringReq.Id equals status.RingRequirementId into reqStatuses
                                                           from status in reqStatuses.DefaultIfEmpty()
                                                           join approval in Repo.RingApprovals.Where( a => a.UserId == userIdForStatuses && !a.RecalledByWarriorTs.HasValue && !a.ReturnedTs.HasValue ) on p.RingId equals approval.RingId into approvals
                                                           from approval in approvals.DefaultIfEmpty()
                                                           where p.UserId == userIdForStatuses
                                                           select new { p.Id, Ring = p, Req = ringReq, Status = status, Approval = approval }
                        ), cancellationToken );
            var rings = pinnedRings.Select( p => p.Ring ).Distinct().GroupJoin( pinnedRings.Select( p => p.Req ), o => o.RingId, i => i.RingId, ( c, reqs ) => new { PinnedRing = c, Reqs = reqs } );

            var result = new List<PinnedRing>();
            foreach ( var c in rings.ToArray() )
            {
                var pinnedRingList = pinnedRings.Where( pc => pc.Ring.RingId == c.PinnedRing.Ring.Id );
                var completedReqs = pinnedRingList.Where( pc => pc.Status != null && pc.Req != null ).Select( r => r.Req ).ToArray();
                var approval = pinnedRingList.FirstOrDefault( pr => pr.Approval != null );
                var totalWeight = c.Reqs.Where( r => r != null ).Sum( r => r.Weight );
                c.PinnedRing.PercentComplete = totalWeight == 0 ? 0 : completedReqs.Sum( r => r.Weight ) * 100 / totalWeight;
                if ( c.PinnedRing.PercentComplete < 100 || approval == null )
                {
                    result.Add( c.PinnedRing );
                }
            }
            return result;
        }

        public async Task<Ring> AddAsync( Ring ring, CancellationToken cancellationToken )
        {
            var ringIndexes = Repo.Rings.Select( r => r.Index );
            var maxIndexInDb = await Queries.AnyAsync( ringIndexes, cancellationToken ) ? await Queries.MaxAsync( ringIndexes, cancellationToken ) : 0;
            ring.Index = maxIndexInDb + 1;
            Repo.Add( ring );
            await Uow.SaveChangesAsync( cancellationToken );
            return ring;
        }

        public async Task<Ring> DeleteRingAsync( Guid id, CancellationToken cancellationToken )
        {
            var ring = await Repo.FindRingAsync( id, cancellationToken );
            if ( ring == null )
            {
                return null;
            }

            Repo.Remove( ring );
            await Uow.SaveChangesAsync( cancellationToken );
            return ring;
        }

        public async Task<IEnumerable<Ring>> UpdateRingOrderAsync( IEnumerable<GoalIndexEntry> request, CancellationToken cancellationToken )
        {
            foreach ( var ring in request )
            {
                var ringToShift = await Repo.FindRingAsync( ring.Id, cancellationToken );
                ringToShift.Index = ring.Index;
                Repo.Update( ringToShift );
            }
            await Uow.SaveChangesAsync( cancellationToken );
            return await Queries.ToArrayAsync( Repo.Rings.OrderBy( r => r.Index ), cancellationToken );
        }

        public async Task<FileDetail> GetImage( Guid ringId, CancellationToken cancellationToken )
        {
            var fileResult = await FileProvider.DownloadFile( WarriorsGuildFileType.RingImage, ringId.ToString(), cancellationToken );
            return new FileDetail( fileResult.FilePathToServe, null, fileResult.ContentType );
        }

        public async Task UploadImageAsync( Guid ringId, string fileExtension, string localFileName, string mediaType, CancellationToken cancellationToken )
        {
            var ring = await Repo.FindRingAsync( ringId, cancellationToken );
            ring.ImageUploaded = _dateTimeProvider.GetCurrentDateTime();
            ring.ImageExtension = fileExtension;
            Repo.Update( ring );
            await Uow.SaveChangesAsync( cancellationToken );
        }

        public async Task UploadGuideAsync( Guid ringId, string fileExtension, byte[] file, string mediaType, CancellationToken cancellationToken )
        {
            await FileProvider.UploadFileAsync( WarriorsGuildFileType.Guide, file, ringId.ToString(), mediaType, cancellationToken );
            var ring = await Repo.FindRingAsync( ringId, cancellationToken );
            ring.GuideUploaded = _dateTimeProvider.GetCurrentDateTime();
            ring.GuideFileExtension = fileExtension;
            Repo.Update( ring );
            await Uow.SaveChangesAsync( cancellationToken );
        }

        public async Task<FileDetail> GetGuideAsync( Guid ringId, CancellationToken cancellationToken )
        {
            var fileResult = await FileProvider.DownloadFile( WarriorsGuildFileType.Guide, ringId.ToString(), cancellationToken );
            var ring = await Queries.SingleOrDefaultAsync( Repo.Rings.Where( r => r.Id == ringId && r.GuideUploaded.HasValue ), cancellationToken );
            return new FileDetail( fileResult.FilePathToServe, ring?.Name + ring?.GuideFileExtension, fileResult.ContentType );
        }

        public async Task<FileUploadResult> UploadProofOfCompletionAsync( string attachmentId, string fileExtension, byte[] file, string mediaType, CancellationToken cancellationToken )
        {
            return await FileProvider.UploadFileAsync( WarriorsGuildFileType.ProofOfCompletion, file, attachmentId.ToString(), mediaType, cancellationToken );
        }

        public async Task<FileDetail> GetProofOfCompletionAsync( Guid oneUseFileKey, CancellationToken cancellationToken )
        {
            var attachment = await Queries.SingleOrDefaultAsync( ProofRepo.Attachments
                                            .Where( poca => ProofRepo.DownloadKeys.Any( a => a.Key == oneUseFileKey
                                                                                && a.AttachmentId == poca.Id ) ), cancellationToken );

            var filePath = await FileProvider.DownloadFile( WarriorsGuildFileType.ProofOfCompletion, attachment.StorageKey, cancellationToken );
            var keyObject = await ProofRepo.FindKeyAsync( oneUseFileKey, cancellationToken );
            ProofRepo.Remove( keyObject );
            await Uow.SaveChangesAsync( cancellationToken );
            return new FileDetail( filePath.FilePathToServe, oneUseFileKey + attachment.FileExtension, filePath.ContentType );
        }

        public async Task PinAsync( Guid id, Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            var ring = await GetAsync( id, cancellationToken );
            if ( !await Queries.AnyAsync( Repo.PinnedRings.Where( e => e.UserId == userIdForStatuses && e.RingId == ring.Id ), cancellationToken ) )
            {
                Repo.Add( new PinnedRing() { Ring = ring, RingId = ring.Id, UserId = userIdForStatuses } );
                await Uow.SaveChangesAsync( cancellationToken );
            }
        }

        public async Task UnpinAsync( Guid ringId, Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            var pinnedRing = await Repo.FindPinnedRingAsync( userIdForStatuses, ringId, cancellationToken );
            if ( pinnedRing != null )
            {
                Repo.Remove( pinnedRing );
                await Uow.SaveChangesAsync( cancellationToken );
            }
        }

        public async Task<IEnumerable<RingStatus>> GetRingStatus( CancellationToken cancellationToken )
        {
            return await Queries.ToArrayAsync( Repo.RingStatuses, cancellationToken );
        }

        public async Task<IEnumerable<RingStatus>> GetStatusesAsync( Guid ringId, Guid userId, CancellationToken cancellationToken )
        {
            return await Queries.ToArrayAsync( Repo.RingStatuses.Where( rs => rs.RingId == ringId && rs.UserId == userId && !rs.RecalledByWarriorTs.HasValue && !rs.ReturnedTs.HasValue ), cancellationToken );
        }

        public Task<RingStatus> GetRingStatusAsync( int id, CancellationToken cancellationToken )
        {
            return Repo.FindStatusAsync( id, cancellationToken );
        }

        public async Task<IEnumerable<UnassignedRingViewModel>> GetUnassignedPendingOrApproved( Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            var rings = await Queries.ToArrayAsync( Repo.RingApprovalsWithRing
                                                    .Where( ra => ra.UserId == userIdForStatuses && ra.ApprovedAt.HasValue )
                                                    .Where( ra => !Repo.RankStatusRings.Any( rsr => rsr.RingId == ra.RingId && rsr.UserId == userIdForStatuses ) ), cancellationToken );
            return rings.Select( ra => new UnassignedRingViewModel()
            {
                Name = ra.Ring.Name,
                RingId = ra.RingId,
                Type = ra.Ring.Type.ToString(),
                ImageUploaded = ra.Ring.ImageUploaded,
                ImageExtension = ra.Ring.ImageExtension,
                HasImage = ra.Ring.ImageUploaded != null
            } ).ToArray();
        }

        public async Task<RecordRingCompletionResponse> RecordCompletionAsync( RingStatusUpdateModel ringForStatus, Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            var response = new RecordRingCompletionResponse();

            var ss = await Queries.FirstOrDefaultAsync( Repo.RingStatuses.Where( rs => rs.RingId == ringForStatus.RingId
                                                             && rs.RingRequirementId == ringForStatus.RingRequirementId
                                                             && rs.UserId == userIdForStatuses && !rs.RecalledByWarriorTs.HasValue && !rs.ReturnedTs.HasValue ), cancellationToken );

            if ( ss == null )
            {
                var approvalrecord = await Queries.FirstOrDefaultAsync( Repo.RingApprovals.Where( ra => ra.UserId == userIdForStatuses && ra.RingId == ringForStatus.RingId && !ra.RecalledByWarriorTs.HasValue && !ra.ReturnedTs.HasValue )
                .OrderByDescending( r => r.ApprovedAt ), cancellationToken );
                if ( approvalrecord == null || approvalrecord.ApprovedAt.HasValue )
                {
                    var statusToSave = _ringMapper.CreateRingStatus( ringForStatus.RingId, ringForStatus.RingRequirementId, warriorCompletedTs: _dateTimeProvider.GetCurrentDateTime(), null, userIdForStatuses );
                    Repo.Add( statusToSave );
                    await Uow.SaveChangesAsync( cancellationToken );
                    response.Success = true;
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

            return response;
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
            ProofRepo.Add( entity );
            await Uow.SaveChangesAsync( cancellationToken );
            return entity.Id;
        }

        public async Task<IEnumerable<PendingApprovalDetail>> GetPendingApprovalsAsync( Guid userId, CancellationToken cancellationToken )
        {
            var approvalRecords = await Queries.ToArrayAsync( Repo.RingApprovalsWithRing
                .Where( ra => ra.UserId == userId && !ra.RecalledByWarriorTs.HasValue && !ra.ReturnedTs.HasValue && !ra.ApprovedAt.HasValue ), cancellationToken );
            var response = new List<PendingApprovalDetail>();
            foreach ( var ar in approvalRecords )
            {
                var requirements = Repo.RingRequirements.Where( r => r.RingId == ar.RingId );
                var statusEntries = Repo.RingStatuses.Where( rs => rs.RingId == ar.RingId && rs.UserId == userId && !rs.GuardianCompleted.HasValue && !rs.RecalledByWarriorTs.HasValue && !rs.ReturnedTs.HasValue );
                var pendingRequirements = await Queries.ToArrayAsync( requirements.Where( rr => statusEntries.Any( se => se.RingRequirementId == rr.Id ) ), cancellationToken );
                response.Add( new PendingApprovalDetail()
                {
                    ApprovalRecordId = ar.Id,
                    RingId = ar.RingId,
                    RingName = ar.Ring.Name,
                    RingImageUploaded = ar.Ring.ImageUploaded,
                    WarriorCompleted = ar.CompletedAt,
                    GuardianConfirmed = ar.ApprovedAt,
                    ImageExtension = ar.Ring.ImageExtension,
                    UnconfirmedRequirements = pendingRequirements
                } );
            }
            return response;
        }

        public async Task<IEnumerable<Guid>> GetWarriorIdsWithPendingApprovalsAsync( IEnumerable<Guid> warriorIds, CancellationToken cancellationToken )
        {
            var ids = warriorIds.ToArray();
            if ( ids.Length == 0 )
            {
                return Array.Empty<Guid>();
            }

            return await Queries.ToArrayAsync( Repo.RingApprovals
                .Where( ra => ids.Contains( ra.UserId ) && !ra.RecalledByWarriorTs.HasValue && !ra.ReturnedTs.HasValue && !ra.ApprovedAt.HasValue )
                .Select( ra => ra.UserId )
                .Distinct(), cancellationToken );
        }

        public async Task<PendingApprovalDetail> GetPendingApprovalAsync( Guid userId, Guid ringId, CancellationToken cancellationToken )
        {
            var approval = await Queries.FirstOrDefaultAsync( Repo.RingApprovalsWithRing
                .Where( ra => ra.UserId == userId && ra.RingId == ringId && !ra.RecalledByWarriorTs.HasValue && !ra.ReturnedTs.HasValue ), cancellationToken );
            if ( approval == null ) return null;
            return new PendingApprovalDetail()
            {
                ApprovalRecordId = approval.Id,
                RingId = approval.RingId,
                RingName = approval.Ring.Name,
                RingImageUploaded = approval.Ring.ImageUploaded,
                WarriorCompleted = approval.CompletedAt,
                GuardianConfirmed = approval.ApprovedAt,
                ImageExtension = approval.Ring.ImageExtension
            };
        }

        public async Task<RingSubmissionResult> SubmitForApprovalAsync( Guid userId, Guid ringId, CancellationToken cancellationToken )
        {
            var result = new RingSubmissionResult();
            var status = await Queries.FirstOrDefaultAsync( Repo.RingApprovals.Where( c => c.RingId == ringId && c.UserId == userId && !c.RecalledByWarriorTs.HasValue && !c.ReturnedTs.HasValue && !c.ApprovedAt.HasValue ), cancellationToken );
            if ( status != null )
            {
                result.Error = "A pending approval record already exists";
                return result;
            }

            var requirements = await Queries.ToListAsync( Repo.RingRequirements.Where( r => r.RingId == ringId ), cancellationToken );
            var totalWeight = requirements.Sum( r => r.Weight );
            var completedRequirementIds = await Queries.ToListAsync( Repo.RingStatuses.Where( s => s.RingId == ringId && s.UserId == userId && !s.RecalledByWarriorTs.HasValue && !s.ReturnedTs.HasValue ).Select( s => s.RingRequirementId ), cancellationToken );
            var completedWeight = requirements.Where( r => completedRequirementIds.Contains( r.Id ) ).Sum( r => r.Weight );
            var percentComplete = totalWeight == 0 ? 0 : completedWeight * 100 / totalWeight;
            if ( percentComplete < 100 )
            {
                result.Error = "Every requirement must be complete before this ring can be submitted.";
                return result;
            }

            var newRingApproval = new RingApproval();
            newRingApproval.RingId = ringId;
            newRingApproval.UserId = userId;
            newRingApproval.CompletedAt = _dateTimeProvider.GetCurrentDateTime();
            Repo.Add( newRingApproval );
            await Uow.SaveChangesAsync( cancellationToken );
            await NotifyGuardiansOfRequestForPromotion( ringId, userId, cancellationToken );
            result.Success = true;
            result.Approval = newRingApproval;
            return result;
        }

        public async Task ReturnAsync( Guid approvalRecordId, Guid userId, string userReason, CancellationToken cancellationToken )
        {
            var status = await Queries.FirstOrDefaultAsync( Repo.RingApprovals.Where( c => c.Id == approvalRecordId && c.UserId == userId && !c.RecalledByWarriorTs.HasValue && !c.ReturnedTs.HasValue && !c.ApprovedAt.HasValue ), cancellationToken );
            if ( status != null )
            {
                status.ReturnedTs = _dateTimeProvider.GetCurrentDateTime();
                status.ReturnedReason = userReason;
                Repo.Update( status );
                await Uow.SaveChangesAsync( cancellationToken );
            }
        }

        public async Task<ApproveProgressResponse> ApproveProgressAsync( Guid approvalRecordId, Guid currentUserId, CancellationToken cancellationToken )
        {
            var response = new ApproveProgressResponse();

            var approvalRecord = await Repo.FindApprovalAsync( approvalRecordId, cancellationToken );
            if ( approvalRecord != null )
            {
                if ( !await UserProvider.UserIsRelatedToWarrior( currentUserId, approvalRecord.UserId, cancellationToken ) )
                {
                    response.Success = false;
                    response.Error = "Invalid user was supplied for status update";
                }
                else if ( !approvalRecord.ApprovedAt.HasValue )
                {
                    var ss = await Queries.ToArrayAsync( Repo.RingStatuses.Where( rs => rs.RingId == approvalRecord.RingId && rs.UserId == approvalRecord.UserId && !rs.GuardianCompleted.HasValue && !rs.RecalledByWarriorTs.HasValue && !rs.ReturnedTs.HasValue ), cancellationToken );
                    var currentTime = _dateTimeProvider.GetCurrentDateTime();
                    foreach ( var s in ss )
                    {
                        s.GuardianCompleted = currentTime;
                        Repo.Update( s );
                    }
                    approvalRecord.ApprovedAt = currentTime;
                    Repo.Update( approvalRecord );
                    await Uow.SaveChangesAsync( cancellationToken );
                    response.Success = true;
                }
                else
                {
                    response.Success = false;
                    response.Error = "This ring has already been approved";
                }
            }
            else
            {
                response.Success = false;
                response.Error = "The approval record was not found";
            }
            return response;
        }

        public async Task<RingStatus> PostRingStatusAsync( RingStatus ringStatus, CancellationToken cancellationToken )
        {
            Repo.Add( ringStatus );
            await Uow.SaveChangesAsync( cancellationToken );
            return ringStatus;
        }

        public async Task<DeleteRingStatusResponse> DeleteRingStatusAsync( RingStatusUpdateModel ringFOrStatus, Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            var response = new DeleteRingStatusResponse();
            var ringStatus = await Queries.SingleOrDefaultAsync( Repo.RingStatuses.Where( rs => rs.RingId == ringFOrStatus.RingId && rs.RingRequirementId == ringFOrStatus.RingRequirementId && rs.UserId == userIdForStatuses && !rs.RecalledByWarriorTs.HasValue && !rs.ReturnedTs.HasValue ), cancellationToken );
            if ( ringStatus == null )
            {
                response.Error = "The given requirement is not marked as complete";
            }
            else if ( ringStatus.GuardianCompleted.HasValue )
            {
                response.Error = "This requirement completion cannot be undone because it has already been approved";
            }
            else
            {
                ringStatus.RecalledByWarriorTs = _dateTimeProvider.GetCurrentDateTime();
                Repo.Update( ringStatus );
                var pocToDelete = await Queries.ToArrayAsync( ProofRepo.Attachments.Where( a => a.RequirementId == ringFOrStatus.RingRequirementId && a.UserId == userIdForStatuses ), cancellationToken );
                foreach ( var p in pocToDelete )
                {
                    ProofRepo.SetDeleted( p );
                }
                await Uow.SaveChangesAsync( cancellationToken );
                response.Success = true;
            }
            return response;
        }

        public async Task<IEnumerable<MinimalGoalDetail>> GetAttachmentsForRingStatusAsync( Guid requirementId, Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            return await Queries.ToArrayAsync( ProofRepo.Attachments.Where( r => r.RequirementId == requirementId && r.UserId == userIdForStatuses )
                                                .Select( r => new MinimalAttachmentDetail() { Id = r.Id } ), cancellationToken );
        }

        public Task<ProofOfCompletionAttachment> GetProofOfCompletionAttachmentByIdAsync( Guid attachmentId, CancellationToken cancellationToken )
        {
            return Queries.SingleOrDefaultAsync( ProofRepo.Attachments.Where( a => a.Id == attachmentId ), cancellationToken );
        }

        public async Task SaveProofOfCompletionOneUseFileKeyAsync( Guid attachmentId, Guid fileKey, CancellationToken cancellationToken )
        {
            ProofRepo.Add( new SingleUseFileDownloadKey() { AttachmentId = attachmentId, Key = fileKey } );
            await Uow.SaveChangesAsync( cancellationToken );
        }

        public async Task<IEnumerable<RingRequirementViewModel>> GetRequirementsWithStatusAsync( Guid ringId, Guid userId, CancellationToken cancellationToken )
        {
            var requirements = await GetRequirementsAsync( ringId, cancellationToken );
            var statuses = await GetStatusesAsync( ringId, userId, cancellationToken );
            if ( requirements == null )
            {
                return null;
            }

            var requirementIds = requirements.Where( r => r.RequireAttachment ).Select( r => r.Id ).ToArray();
            var attachments = requirementIds.Length == 0
                ? Array.Empty<ProofOfCompletionAttachment>()
                : await Queries.ToArrayAsync( ProofRepo.Attachments.Where( a => requirementIds.Contains( a.RequirementId ) && a.UserId == userId ), cancellationToken );

            var result = new List<RingRequirementViewModel>();
            foreach ( var requirement in requirements )
            {
                var status = statuses?.FirstOrDefault( s => s.RingRequirementId == requirement.Id );
                IEnumerable<MinimalGoalDetail> requirementAttachments = new MinimalGoalDetail[ 0 ];
                if ( requirement.RequireAttachment && status != null )
                {
                    requirementAttachments = attachments.Where( a => a.RequirementId == requirement.Id ).Select( a => new MinimalAttachmentDetail() { Id = a.Id } ).ToArray();
                }
                result.Add( _ringMapper.CreateRequirementViewModel( requirement, status, requirementAttachments ) );
            }
            return result;
        }

        public async Task NotifyGuardiansOfRequestForPromotion( Guid ringId, Guid userId, CancellationToken cancellationToken )
        {
            try
            {
                var ring = await Repo.FindRingAsync( ringId, cancellationToken );
                var guardians = await AccountRepo.GetGuardianEmailsForWarriorAsync( userId, cancellationToken );
                var user = await AccountRepo.GetUserByIdAsync( userId, cancellationToken );
                var httpReq = _httpContextAccessor.HttpContext.Request;
                var htmlBody = $@"<h1>{user.FirstName} {user.LastName.Substring( 0, 1 )} has completed a Warrior Ring!</h1><br /><br /><p>He has completed 100% of the <span style='font-weight: bold'>{ring.Name}</span> ring and is awaiting your confirmation.</p>
                                <p><a style='color:#af111c' href='{string.Format( "{0}://{1}", httpReq.Scheme, httpReq.Host )}'>Click Here</a> to review.</p>";
                await emailProvider.SendAsync( $"{user.FirstName} {user.LastName.Substring( 0, 1 )} requesting your confirmation", htmlBody, guardians, EmailView.Generic, cancellationToken );
            }
            catch ( Exception ex )
            {
                Logger.LogError( ex, "An error occurred sending request for review email", ringId, userId );
            }
        }
    }
}
