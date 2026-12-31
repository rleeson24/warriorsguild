using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Data.Models.Ranks;
using WarriorsGuild.Data.Models.Ranks.Status;
using WarriorsGuild.DataAccess;
using WarriorsGuild.DataAccess.Models;
using WarriorsGuild.Email;
using WarriorsGuild.Helpers.Utilities;
using WarriorsGuild.Providers;
using WarriorsGuild.Ranks.Mappers;
using WarriorsGuild.Ranks.ViewModels;

namespace WarriorsGuild.Ranks
{
    public class RankApprovalsProvider : IRankApprovalsProvider
    {
        private readonly IEmailProvider emailProvider;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private IRanksProviderHelpers RpHelpers { get; }

        private IRankMapper _rankMapper { get; }
        private IDateTimeProvider _dateTimeProvider { get; }
        private ILogger<RanksProvider> Logger { get; }
        private IUserProvider _userProvider { get; }

        private IUnitOfWork _uow { get; }
        private IRankRepository _repo { get; }
        private IAccountRepository _accountRepo { get; }
        private IProofOfCompletionRepository _proofRepo { get; }
        private IQueryableExecutor _queries { get; }

        public RankApprovalsProvider( IUnitOfWork uow, IRankRepository repo, IAccountRepository accountRepo, IProofOfCompletionRepository proofRepo, IQueryableExecutor queries, IRankMapper rankMapper, IDateTimeProvider dateTimeProvider, IRanksProviderHelpers rpHelpers,
                            IUserProvider userProvider, ILogger<RanksProvider> logger, IEmailProvider emailProvider,
                            IHttpContextAccessor httpContextAccessor )
        {
            RpHelpers = rpHelpers;
            this.emailProvider = emailProvider;
            _httpContextAccessor = httpContextAccessor;
            _rankMapper = rankMapper;
            _dateTimeProvider = dateTimeProvider;
            Logger = logger;
            _userProvider = userProvider;
            _uow = uow;
            _repo = repo;
            _accountRepo = accountRepo;
            _proofRepo = proofRepo;
            _queries = queries;
        }

        public async Task<IEnumerable<PendingApprovalDetail>> GetPendingApprovalsAsync( Guid userId, CancellationToken cancellationToken )
        {
            var response = new List<PendingApprovalDetail>();
            var approvalRecords = await _queries.ToArrayAsync( _repo.RankApprovalsWithRank
                .Where( ra => ra.UserId == userId && !ra.RecalledByWarriorTs.HasValue && !ra.ReturnedTs.HasValue && !ra.ApprovedAt.HasValue ), cancellationToken );
            if ( !approvalRecords.Any() )
            {
                return response;
            }

            var rankIds = approvalRecords.Select( ar => ar.RankId ).Distinct().ToArray();
            var statusEntries = await _queries.ToArrayAsync( _repo.RankStatuses
                .Where( rs => rankIds.Contains( rs.RankId ) && rs.UserId == userId && !rs.GuardianCompleted.HasValue && !rs.RecalledByWarriorTs.HasValue && !rs.ReturnedTs.HasValue ), cancellationToken );
            var pendingRequirementIds = statusEntries.Select( s => s.RankRequirementId ).Distinct().ToArray();
            var pendingRequirements = pendingRequirementIds.Length == 0
                ? Array.Empty<RankRequirement>()
                : await _queries.ToArrayAsync( _repo.RankRequirements.Where( rr => rankIds.Contains( rr.RankId ) && pendingRequirementIds.Contains( rr.Id ) ), cancellationToken );
            var completedRings = pendingRequirements.Any( r => r.RequireRing )
                ? await _queries.ToArrayAsync( _repo.RankStatusRingsWithRing.Where( r => rankIds.Contains( r.RankId ) && r.UserId == userId ), cancellationToken )
                : Array.Empty<RankStatusCompletedRing>();
            var rankCrosses = pendingRequirements.Any( r => r.RequireCross )
                ? await _queries.ToArrayAsync( _repo.RankCrossesWithCross.Where( r => rankIds.Contains( r.RankId ) ), cancellationToken )
                : Array.Empty<RankRequirementCross>();
            var attachments = pendingRequirements.Any( r => r.RequireAttachment )
                ? await _queries.ToArrayAsync( _proofRepo.Attachments.Where( a => pendingRequirementIds.Contains( a.RequirementId ) && a.UserId == userId ), cancellationToken )
                : Array.Empty<ProofOfCompletionAttachment>();

            foreach ( var ar in approvalRecords )
            {
                var approvalStatuses = statusEntries.Where( s => s.RankId == ar.RankId ).ToArray();
                var approvalRequirementIds = approvalStatuses.Select( s => s.RankRequirementId ).Distinct().ToArray();
                var approvalRequirements = pendingRequirements.Where( rr => rr.RankId == ar.RankId && approvalRequirementIds.Contains( rr.Id ) );

                var unconfirmedRequirements = new List<RankRequirementViewModel>();
                foreach ( var requirement in approvalRequirements )
                {
                    var relatedStatusEntry = approvalStatuses.Single( s => s.RankRequirementId == requirement.Id );
                    IEnumerable<MinimalRingDetail> rings = new MinimalRingDetail[ 0 ];
                    IEnumerable<MinimalCrossDetail> crosses = new MinimalCrossDetail[ 0 ];
                    IEnumerable<MinimalGoalDetail> requirementAttachments = new MinimalGoalDetail[ 0 ];
                    if ( requirement.RequireRing )
                    {
                        rings = completedRings.Where( r => r.RankId == ar.RankId && r.RankRequirementId == requirement.Id ).Select( r => new MinimalRingDetail()
                        {
                            Id = r.RingId,
                            Name = r.Ring.Name,
                            ImageUploaded = r.Ring.ImageUploaded,
                            ImageExtension = r.Ring.ImageExtension
                        } ).ToArray();
                    }
                    if ( requirement.RequireCross )
                    {
                        crosses = rankCrosses.Where( r => r.RankId == ar.RankId && r.RankRequirementId == requirement.Id ).Select( r => new MinimalCrossDetail()
                        {
                            Id = r.CrossId,
                            Name = r.Cross.Name,
                            ImageUploaded = r.Cross.ImageUploaded,
                            ImageExtension = r.Cross.ImageExtension
                        } ).ToArray();
                    }
                    if ( requirement.RequireAttachment )
                    {
                        requirementAttachments = attachments.Where( a => a.RequirementId == requirement.Id ).Select( a => new MinimalAttachmentDetail() { Id = a.Id } ).ToArray();
                    }
                    unconfirmedRequirements.Add( _rankMapper.CreateRequirementViewModel( requirement, relatedStatusEntry.WarriorCompleted, null, rings, crosses, requirementAttachments ) );
                }

                response.Add( new PendingApprovalDetail()
                {
                    ApprovalRecordId = ar.Id,
                    RankId = ar.RankId,
                    RankName = ar.Rank.Name,
                    UserId = ar.UserId,
                    RankImageUploaded = ar.Rank.ImageUploaded,
                    PercentComplete = ar.PercentComplete,
                    ImageExtension = ar.Rank.ImageExtension,
                    UnconfirmedRequirements = unconfirmedRequirements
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

            return await _queries.ToArrayAsync( _repo.RankApprovals
                .Where( ra => ids.Contains( ra.UserId ) && !ra.RecalledByWarriorTs.HasValue && !ra.ReturnedTs.HasValue && !ra.ApprovedAt.HasValue )
                .Select( ra => ra.UserId )
                .Distinct(), cancellationToken );
        }

        public async Task<IEnumerable<PendingApprovalDetail>> AllApprovalsForRank( Guid rankId, Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            var ar = await _queries.ToArrayAsync( _repo.RankApprovals
                .Where( ra => ra.RankId == rankId && ra.UserId == userIdForStatuses )
                .OrderByDescending( r => r.CompletedAt ), cancellationToken );
            return ar.Select( a => new PendingApprovalDetail()
            {
                ApprovalRecordId = a.Id,
                RankId = a.RankId,
                UserId = a.UserId,
                PercentComplete = a.PercentComplete,
                GuardianApprovedTs = a.ApprovedAt,
                WarriorCompletedTs = a.CompletedAt,
                ReturnedTs = a.RecalledByWarriorTs ?? a.ReturnedTs,
                ReturnReason = a.ReturnedReason
            } ).ToArray();
        }

        public async Task<RecordCompletionResponse> SubmitForApprovalAsync( Guid rankId, Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            var response = new RecordCompletionResponse();
            var approvalrecord = await _queries.FirstOrDefaultAsync( _repo.RankApprovals.Where( ra => ra.UserId == userIdForStatuses && ra.RankId == rankId && !ra.RecalledByWarriorTs.HasValue && !ra.ReturnedTs.HasValue )
                .OrderByDescending( r => r.CompletedAt ), cancellationToken );
            var percentApproved = approvalrecord?.PercentComplete ?? 0;
            if ( approvalrecord == null || approvalrecord.ApprovedAt.HasValue )
            {
                var totalCompleted = await RpHelpers.GetTotalCompletedPercent( rankId, userIdForStatuses, cancellationToken );
                var lastApprovedMilestone = 0;
                if ( percentApproved == 100 ) lastApprovedMilestone = 100;
                else if ( percentApproved >= 66 ) lastApprovedMilestone = 66;
                else if ( percentApproved >= 33 ) lastApprovedMilestone = 33;
                if ( totalCompleted == 100 || totalCompleted - lastApprovedMilestone >= 33 )
                {
                    var approvalEntry = _rankMapper.CreateRankApproval( rankId: rankId, userIdForStatuses, totalCompleted, _dateTimeProvider.GetCurrentDateTime() );
                    _repo.Add( approvalEntry );
                    await _uow.SaveChangesAsync( cancellationToken );
                    var rank = await _queries.SingleOrDefaultAsync( _repo.Ranks.Where( r => r.Id == rankId ), cancellationToken );
                    await NotifyGuardiansOfRequestForPromotion( rank, totalCompleted, userIdForStatuses, cancellationToken );
                    response.Success = true;
                    response.ApprovalRecordId = approvalEntry.Id;
                }
                else
                {
                    response.Success = false;
                    response.Error = "You must complete at least 33% more of this rank before requesting approval.";
                }
            }
            else
            {
                response.Success = false;
                response.Error = "There is currently a pending approval record.  Your Guardian must approve it before you can continue.";
            }
            return response;
        }

        public async Task<bool> ReturnAsync( Guid approvalRecordId, Guid userId, string userReason, CancellationToken cancellationToken )
        {
            var status = await _queries.FirstOrDefaultAsync( _repo.RankApprovalsWithRank.Where( c => c.Id == approvalRecordId && !c.RecalledByWarriorTs.HasValue && !c.ReturnedTs.HasValue ), cancellationToken );
            if ( status == null || !status.ApprovedAt.HasValue || !await _userProvider.UserIsRelatedToWarrior( userId, status.UserId, cancellationToken ) )
            {
                return false;
            }

            var tracked = await _repo.FindApprovalAsync( approvalRecordId, cancellationToken );
            tracked.ReturnedTs = _dateTimeProvider.GetCurrentDateTime();
            tracked.ReturnedReason = userReason;
            tracked.ReturnedBy = userId;
            await _uow.SaveChangesAsync( cancellationToken );
            status.ReturnedReason = userReason;
            await NotifyWarriorOfReturnedRequest( status, userId, cancellationToken );
            return true;
        }

        public async Task RecallAsync( Guid approvalRecordId, Guid userId, CancellationToken cancellationToken )
        {
            var status = await _repo.FindApprovalAsync( approvalRecordId, cancellationToken );
            if ( status != null && !status.RecalledByWarriorTs.HasValue && !status.ReturnedTs.HasValue && !status.ApprovedAt.HasValue )
            {
                status.RecalledByWarriorTs = _dateTimeProvider.GetCurrentDateTime();
                await _uow.SaveChangesAsync( cancellationToken );
            }
        }

        public async Task<RecordCompletionResponse> ApproveProgressAsync( Guid approvalRecordId, Guid currentUserId, CancellationToken cancellationToken )
        {
            var response = new RecordCompletionResponse();

            var approvalRecord = await _repo.FindApprovalAsync( approvalRecordId, cancellationToken );
            if ( approvalRecord != null )
            {
                if ( !await _userProvider.UserIsRelatedToWarrior( currentUserId, approvalRecord.UserId, cancellationToken ) )
                {
                    response.Success = false;
                    response.Error = "Invalid user was supplied for status update";
                }
                else if ( !approvalRecord.ApprovedAt.HasValue )
                {
                    var ss = await _queries.ToArrayAsync( _repo.RankStatuses
                        .Where( rs => rs.RankId == approvalRecord.RankId && rs.UserId == approvalRecord.UserId && !rs.GuardianCompleted.HasValue && !rs.RecalledByWarriorTs.HasValue && !rs.ReturnedTs.HasValue ), cancellationToken );
                    var relatedRingsAndCrossesAreApproved = await RpHelpers.AllAssociatedRingsAndCrossesAreCompletedAndApprovedAsync( approvalRecord.RankId, ss.Select( s => s.RankRequirementId ), approvalRecord.UserId, cancellationToken );
                    if ( relatedRingsAndCrossesAreApproved )
                    {
                        var currentTime = _dateTimeProvider.GetCurrentDateTime();
                        foreach ( var s in ss )
                        {
                            s.GuardianCompleted = currentTime;
                            _repo.Update( s );
                        }
                        approvalRecord.ApprovedAt = currentTime;
                        await _uow.SaveChangesAsync( cancellationToken );
                        response.Success = true;
                    }
                    else
                    {
                        response.Error = "All Crosses and Rings must be approved before you can approve the promotion";
                        response.Success = false;
                    }
                }
                else
                {
                    response.Success = false;
                    response.Error = "This stage has already been approved";
                }
            }
            else
            {
                response.Success = false;
                response.Error = "The approval record was not found";
            }
            return response;
        }

        public async Task MarkGuardianReviewedAsync( RankStatus existingChild, CancellationToken cancellationToken )
        {
            existingChild.GuardianCompleted = _dateTimeProvider.GetCurrentDateTime();
            _repo.Update( existingChild );
            await _uow.SaveChangesAsync( cancellationToken );
        }

        public async Task NotifyGuardiansOfRequestForPromotion( Rank rank, int totalCompleted, Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            try
            {
                var guardians = await _accountRepo.GetGuardianEmailsForWarriorAsync( userIdForStatuses, cancellationToken );
                var user = await _accountRepo.GetUserByIdAsync( userIdForStatuses, cancellationToken );
                if ( guardians.Length == 0 || user == null )
                    return;
                var requesting = totalCompleted == 100 ? "Round Table" : "Promotion";
                var httpReq = _httpContextAccessor.HttpContext.Request;
                var displayName = $"{user.FirstName} {user.LastName?.Substring( 0, 1 ) ?? ""}.";
                var htmlBody = $@"<h1>{displayName} is requesting a {requesting}</h1><br /><br /><p>He has completed <span style='font-weight: bold'>{totalCompleted}%</span> of <span style='font-weight: bold'>{rank.Name}</span> and is requesting a <span style='font-weight: bold'>{requesting}</span></p>
                                <a style='color:#af111c' href='{string.Format( "{0}://{1}", httpReq.Scheme, httpReq.Host )}'>Click Here</a> to review.";
                await emailProvider.SendAsync( $"{displayName} requesting {requesting}", htmlBody, guardians, EmailView.Generic, cancellationToken );
            }
            catch ( Exception ex )
            {
                Logger.LogError( ex, "An error occurred sending request for promotion email", rank, userIdForStatuses );
            }
        }

        private async Task NotifyWarriorOfReturnedRequest( RankApproval status, Guid guardianUserId, CancellationToken cancellationToken )
        {
            try
            {
                var warriorUser = await _accountRepo.GetUserByIdAsync( status.UserId, cancellationToken );
                var warriors = warriorUser != null ? new[] { warriorUser.Email } : Array.Empty<string>();
                var user = await _accountRepo.GetUserByIdAsync( guardianUserId, cancellationToken );
                var htmlBody = user != null
                    ? $"<p><span style='font-weight: bold'>{user.FirstName} {user.LastName.Substring( 0, 1 )}.</span> has returned your <span style='font-weight: bold'>{status.Rank.Name}</span> request for promotion</p><p>{status.ReturnedReason}</p>"
                    : $"<p>Your <span style='font-weight: bold'>{status.Rank.Name}</span> request for promotion has been returned</p><p>{status.ReturnedReason}</p>";
                await emailProvider.SendAsync( user != null ? $"{user.FirstName} {user.LastName.Substring( 0, 1 )} returned request for promotion" : "Request for promotion returned", htmlBody, warriors, EmailView.Generic, cancellationToken );
            }
            catch ( Exception ex )
            {
                Logger.LogError( ex, "An error occurred sending return rank email", status, guardianUserId );
            }
        }
    }
}
