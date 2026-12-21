using Microsoft.EntityFrameworkCore;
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
using WarriorsGuild.Models;
using WarriorsGuild.Ranks.Models.Status;
using WarriorsGuild.Ranks.ViewModels;

namespace WarriorsGuild.Ranks
{
    public interface IRankRepository
    {
        DbSet<Rank> Ranks { get; }
        DbSet<RankRequirement> Requirements { get; }
        DbSet<RankStatus> Statuses { get; }

        void Add( Rank rank );
        void AddStatusEntry( RankStatus newValues );
        Task DeleteRankAsync( Guid id, CancellationToken cancellationToken );
        void DeleteRankStatus( RankStatus rankStatus );
        Rank Get( Guid id, bool includeRequirements = false );
        IQueryable<Rank> List();
        IQueryable<RankStatus> RankStatuses();
        void Update( RankStatus existingChild );
        void Update( Guid id, Rank existingRank );
        Task UpdateRequirementsAsync( Guid id, IEnumerable<RankRequirementViewModel> requirements, IEnumerable<RankRequirement> existingRequirements, CancellationToken cancellationToken );
        void SetHasImage( Rank rank, string fileExtension );
        void SetHasGuide( Rank rank, string fileExtension );
        Task<RankStatus> GetRequirementStatusAsync( Guid rankId, Guid rankRequirementId, Guid userIdForStatuses, CancellationToken cancellationToken );
        Task<Rank> GetHighestRankWithCompletionsAsync( Guid userIdForStatuses, CancellationToken cancellationToken );
        IQueryable<RankRequirement> GetRequirements( Guid rankId );
        Task<Rank> GetRankByIndexAsync( int index, Guid userIdForStatuses, CancellationToken cancellationToken );
        Task<Rank> GetRankWithGuideAsync( Guid rankId, CancellationToken cancellationToken );
        void UpdateOrder( IEnumerable<GoalIndexEntry> request );
        Task<int> GetMaxRankIndexAsync( CancellationToken cancellationToken );
        void AddApprovalEntry( RankApproval approvalEntry );
        Task<IEnumerable<MinimalCrossDetail>> CrossesForRankReq( Guid rankId, Guid requirementId, CancellationToken cancellationToken );
        Task<RankApproval> GetLatestPendingOrApprovedRankApprovalAsync( Guid rankId, Guid userId, CancellationToken cancellationToken );
        Task PostRankStatusAsync( RankStatus rankStatus, CancellationToken cancellationToken );
        Task<int> GetTotalCompletedPercentAsync( Guid rankId, Guid userIdForStatuses, CancellationToken cancellationToken );
        Task<bool> AllAssociatedRingsAndCrossesAreCompletedAndApprovedAsync( Guid rankId, IEnumerable<Guid> requirementIds, Guid approvalRecordUserId, CancellationToken cancellationToken );
        Task<bool> AllPreviousRanksCompleteAsync( Guid rankId, Guid userId, CancellationToken cancellationToken );
        Task<RecordCompletionResponse> DeleteRankStatusWithRelatedAsync( RankStatusUpdateModel rankForStatus, Guid userIdForStatuses, CancellationToken cancellationToken );
        Task<ProofOfCompletionAttachment> GetProofOfCompletionAttachmentByIdAsync( Guid attachmentId, CancellationToken cancellationToken );
        Task SaveProofOfCompletionOneUseFileKeyAsync( Guid attachmentId, Guid fileKey, CancellationToken cancellationToken );
        Task<Guid> AddProofOfCompletionAttachmentAsync( ProofOfCompletionAttachment entity, CancellationToken cancellationToken );
        Task<ProofOfCompletionAttachment> GetAndConsumeProofOfCompletionByFileKeyAsync( Guid oneUseFileKey, CancellationToken cancellationToken );
        Task<IEnumerable<MinimalCrossDetail>> GetCrossesForRankStatusAsync( Guid rankId, Guid requirementId, CancellationToken cancellationToken );
        Task<IEnumerable<MinimalGoalDetail>> GetAttachmentsForRankStatusAsync( Guid requirementId, Guid userIdForStatuses, CancellationToken cancellationToken );
        Task<IEnumerable<MinimalRingDetail>> GetRingsForRankStatusAsync( Guid rankId, Guid requirementId, Guid userIdForStatuses, CancellationToken cancellationToken );
        Task<RankApproval[]> GetPendingRankApprovalsWithRankAsync( Guid userId, CancellationToken cancellationToken );
        Task<RankApproval[]> GetApprovalsForRankAsync( Guid rankId, Guid userIdForStatuses, CancellationToken cancellationToken );
        Task<RankApproval> GetRankApprovalByIdAsync( Guid approvalRecordId, CancellationToken cancellationToken );
        Task<RankApproval> GetRankApprovalByIdWithRankAsync( Guid approvalRecordId, CancellationToken cancellationToken );
        Task<RankStatus[]> GetUnapprovedRankStatusesAsync( Guid rankId, Guid userId, CancellationToken cancellationToken );
        Task<(RankRequirement[] Requirements, RankStatus[] Statuses)> GetPendingRequirementsWithStatusForApprovalAsync( Guid rankId, Guid userId, CancellationToken cancellationToken );
    }
    public class RankRepository : IRankRepository
    {
        private IGuildDbContext _dbContext { get; }

        public DbSet<Rank> Ranks { get => _dbContext.Ranks; }
        public DbSet<RankRequirement> Requirements { get => _dbContext.RankRequirements; }
        public DbSet<RankStatus> Statuses { get => _dbContext.RankStatuses; }

        public RankRepository( IGuildDbContext db )
        {
            _dbContext = db;
        }

        #region Ranks

        public IQueryable<Rank> List()
        {
            //OrderBy must come after DefaultIfEmpty() or Linq does not respect it
            return _dbContext.Ranks.OrderBy( r => r.Index );
        }

        public async Task<int> GetMaxRankIndexAsync( CancellationToken cancellationToken )
        {
            var rankIndexes = from rank in _dbContext.Ranks.AsNoTracking()
                              orderby rank.Index
                              select rank.Index;
            if ( await rankIndexes.AnyAsync( cancellationToken ) )
            {
                return await rankIndexes.MaxAsync( cancellationToken );
            }
            else
            {
                return 0;
            }
        }

        public void Add( Rank rank )
        {
            _dbContext.Ranks.Add( rank );
        }

        public Rank Get( Guid id, bool includeRequirements = false )
        {
            var result = List();
            if ( includeRequirements ) result = result.Include( r => r.Requirements );
            return result.SingleOrDefault( r => r.Id == id );
        }

        public void Update( Guid id, Rank existingRank )
        {
            // Update parent
            _dbContext.Entry( existingRank ).CurrentValues.SetValues( existingRank );
        }

        public IQueryable<RankRequirement> GetRequirements( Guid rankId )
        {
            return  _dbContext.RankRequirements.Where( rr => rr.RankId == rankId ).OrderBy( rr => rr.Index );
        }

        public async Task UpdateRequirementsAsync( Guid id, IEnumerable<RankRequirementViewModel> requirements, IEnumerable<RankRequirement> existingRequirements, CancellationToken cancellationToken )
        {
            // Delete children
            foreach ( var existingChild in existingRequirements.ToList() )
            {
                if ( !requirements.Any( c => c.Id == existingChild.Id ) )
                {
                    _dbContext.Entry( existingChild ).State = EntityState.Deleted;
                }
            }

            var crossesToRemove = await _dbContext.RankCrosses.Where( rc => rc.RankId == id ).ToArrayAsync( cancellationToken );
            _dbContext.RankCrosses.RemoveRange( crossesToRemove );

            // Update and Insert children
            foreach ( var childModel in requirements )
            {
                var existingChild = existingRequirements
                    .Where( c => c.Id == childModel.Id )
                    .SingleOrDefault();
                if ( !childModel.RequireRing ) childModel.RequiredRingCount = null;
                if ( !childModel.RequireCross ) childModel.RequiredCrossCount = null;
                if ( existingChild != null )
                    // Update child
                    _dbContext.Entry( existingChild ).CurrentValues.SetValues( childModel );
                else
                {
                    _dbContext.RankRequirements.Add( childModel );
                }

                foreach ( var cross in childModel.CrossesToComplete )
                {
                    _dbContext.RankCrosses.Add( new RankRequirementCross()
                    {
                        RankId = childModel.RankId,
                        RankRequirementId = childModel.Id,
                        CrossId = cross.Id
                    } );
                }
            }
        }

        public void SetHasImage( Rank rank, string fileExtension )
        {
            rank.ImageUploaded = DateTime.UtcNow;
            rank.ImageExtension = fileExtension;
            _dbContext.Entry( rank ).State = EntityState.Modified;
        }

        public void SetHasGuide( Rank rank, string fileExtension )
        {
            rank.GuideUploaded = DateTime.UtcNow;
            rank.GuideFileExtension = fileExtension;
            _dbContext.Entry( rank ).State = EntityState.Modified;
        }

        public async Task DeleteRankAsync( Guid rankId, CancellationToken cancellationToken )
        {
            Rank rank = await _dbContext.Ranks.FindAsync( new object[] { rankId }, cancellationToken );
            if ( rank == null )
            {
                return;
            }

            _dbContext.Ranks.Remove( rank );
            await _dbContext.SaveChangesAsync( cancellationToken );
        }
        #endregion

        #region Status
        public IQueryable<RankStatus> RankStatuses()
        {
            return _dbContext.RankStatuses.AsNoTracking();
        }

        public async Task<RankStatus> GetRequirementStatusAsync( Guid rankId, Guid requirementId, Guid userId, CancellationToken cancellationToken )
        {
            return await _dbContext.RankStatuses.AsNoTracking().FirstOrDefaultAsync( rs => rs.RankId == rankId
                                                             && rs.RankRequirementId == requirementId
                                                             && rs.UserId == userId && !rs.RecalledByWarriorTs.HasValue && !rs.ReturnedTs.HasValue, cancellationToken );
        }

        public void AddStatusEntry( RankStatus status )
        {
            _dbContext.RankStatuses.Add( status );
        }

        public void Update( RankStatus existingChild )
        {
            _dbContext.Entry( existingChild ).State = EntityState.Modified;
        }

        public void DeleteRankStatus( RankStatus rankStatus )
        {
            _dbContext.RankStatuses.Remove( rankStatus );
        }

        public void AddApprovalEntry( RankApproval approvalEntry )
        {
            _dbContext.RankApprovals.Add( approvalEntry );
        }

        #endregion

        public async Task<Rank> GetHighestRankWithCompletionsAsync( Guid userIdForStatuses, CancellationToken cancellationToken )
        {
//            var rank = await _dbContext.Ranks.FromSqlRaw( @"
//SELECT * FROM Ranks r
//WHERE EXISTS (SELECT 1 
//                FROM RankRequirements rr
//                INNER JOIN RankStatuses rs
//                    ON rs.rankid = rr.rankid
//                WHERE rr.rankid = r.id AND rs.userid = {userIdForStatuses} AND rs.RecalledByWarriorTs IS NULL AND rs.returnedts IS NULL
//)
//", userIdForStatuses, cancellationToken ).SingleOrDefaultAsync();
//            return rank;

            //var rank2 = await _dbContext.Ranks.FromSqlRaw( @"
            //    SELECT * FROM Ranks r
            //    INNER JOIN RankRequirements rr
            //        ON rr.rankid = r.id
            //    LEFT OUTER JOIN RankStatuses rs
            //        ON rs.rankid = rr.rankid
            //    WHERE rs.userid = {0} AND rs.RecalledByWarriorTs IS NULL AND rs.returnedts IS NULL
            //", userIdForStatuses.ToString("D"), cancellationToken ).SingleOrDefaultAsync();
            //return rank2;
            var query =
                from p in _dbContext.Ranks.AsNoTrackingWithIdentityResolution()
                where _dbContext.RankStatuses.Any( s => s.RankId == p.Id && s.UserId == userIdForStatuses && !s.RecalledByWarriorTs.HasValue && !s.ReturnedTs.HasValue )
                join rr in _dbContext.RankRequirements on p.Id equals rr.RankId into reqs
                from rr in reqs.DefaultIfEmpty()
                join rs in _dbContext.RankStatuses on p.Id equals rs.RankId into stats
                from rs in stats.DefaultIfEmpty()
                select new { Rank = p, p.Requirements, Status = p.Statuses.Where( s => s.UserId == userIdForStatuses && !s.RecalledByWarriorTs.HasValue && !s.ReturnedTs.HasValue ) };
            var rank = await query.FirstOrDefaultAsync( cancellationToken );
            if ( rank != null )
            {
                return rank.Rank;
            }
            else
            {
                return null;
            }
        }

        public async Task<Rank> GetRankByIndexAsync( int index, Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            return (await _dbContext.Ranks.AsNoTracking()
                            .Where( r => r.Index == index )
                            .ToArrayAsync( cancellationToken ))
                            .FirstOrDefault();
        }

        public async Task<Rank> GetRankWithGuideAsync( Guid rankId, CancellationToken cancellationToken )
        {
            return await _dbContext.Ranks.AsNoTracking().SingleOrDefaultAsync( r => r.Id == rankId && r.GuideUploaded.HasValue, cancellationToken );
        }

        private Rank MapToRank( Rank rank, IEnumerable<RankStatus> statuses, IEnumerable<RankRequirement> reqs )
        {
            rank.Requirements = reqs.Where( i => i != null ).ToArray();
            rank.Statuses = statuses.Where( i => i != null ).ToArray();
            return rank;
        }

        public void UpdateOrder( IEnumerable<GoalIndexEntry> request )
        {
            var allRanks = _dbContext.Ranks.ToArray();
            foreach ( var rank in request )
            {
                var rankToShift = allRanks.First( r => r.Id == rank.Id );
                _dbContext.Entry( rankToShift ).Entity.Index = rank.Index;
            }
        }

        public async Task<IEnumerable<MinimalCrossDetail>> CrossesForRankReq( Guid rankId, Guid requirementId, CancellationToken cancellationToken )
        {
            return await _dbContext.RankCrosses.AsNoTracking().Include( r => r.Cross ).Where( r => r.RankId == rankId && r.RankRequirementId == requirementId )
                                                .Select( r => new MinimalCrossDetail()
                                                {
                                                    Id = r.CrossId,
                                                    Name = r.Cross.Name,
                                                    ImageUploaded = r.Cross.ImageUploaded,
                                                    ImageExtension = r.Cross.ImageExtension
                                                } ).ToArrayAsync( cancellationToken );
        }

        public async Task<RankApproval> GetLatestPendingOrApprovedRankApprovalAsync( Guid rankId, Guid userId, CancellationToken cancellationToken )
        {
            return await _dbContext.RankApprovals.AsNoTracking().Where( ra => ra.UserId == userId && ra.RankId == rankId && !ra.RecalledByWarriorTs.HasValue && !ra.ReturnedTs.HasValue )
                .OrderByDescending( r => r.CompletedAt )
                .FirstOrDefaultAsync( cancellationToken );
        }

        public async Task PostRankStatusAsync( RankStatus rankStatus, CancellationToken cancellationToken )
        {
            _dbContext.RankStatuses.Add( rankStatus );
            await _dbContext.SaveChangesAsync( cancellationToken );
        }

        public async Task<int> GetTotalCompletedPercentAsync( Guid rankId, Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            var requirements = await _dbContext.RankRequirements.AsNoTracking().Where( r => r.RankId == rankId ).Select( r => new { Id = r.Id.ToString(), r.Weight } ).ToArrayAsync( cancellationToken );
            var statusEntries = await _dbContext.RankStatuses.AsNoTracking().Where( rs => rs.RankId == rankId && rs.UserId == userIdForStatuses && !rs.RecalledByWarriorTs.HasValue && !rs.ReturnedTs.HasValue ).ToArrayAsync( cancellationToken );

            var fullQuery = requirements.Join( statusEntries.Select( r => r.RankRequirementId.ToString() ), r => r.Id.ToLower(), s => s, ( r, s ) => r.Weight );
            return fullQuery.Sum();
        }

        public async Task<bool> AllAssociatedRingsAndCrossesAreCompletedAndApprovedAsync( Guid rankId, IEnumerable<Guid> requirementIds, Guid approvalRecordUserId, CancellationToken cancellationToken )
        {
            var reqs = await _dbContext.RankRequirements.AsNoTracking().Where( rr => rr.RankId == rankId && requirementIds.Contains( rr.Id ) ).ToArrayAsync( cancellationToken );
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
                        int approvedAssociatedRingsCount = await _dbContext.RankStatusRings.AsNoTracking().CountAsync( r => r.RankId == req.RankId
                                                           && r.RankRequirementId == req.Id
                                                           && r.UserId == approvalRecordUserId
                                                           && _dbContext.RingApprovals.Any( ra => ra.RingId == r.RingId && ra.UserId == approvalRecordUserId && ra.ApprovedAt.HasValue && !ra.ReturnedTs.HasValue && !ra.RecalledByWarriorTs.HasValue ), cancellationToken );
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
                        var approvedAssociatedCrossesCount = await _dbContext.RankStatusCrosses.AsNoTracking().CountAsync( r => r.RankId == req.RankId
                                                                    && r.RankRequirementId == req.Id
                                                                    && r.UserId == approvalRecordUserId
                                                                    && _dbContext.CrossApprovals.Any( ra => ra.CrossId == r.CrossId && ra.UserId == approvalRecordUserId && !ra.DayId.HasValue && ra.ApprovedAt.HasValue && !ra.ReturnedTs.HasValue && !ra.RecalledByWarriorTs.HasValue ), cancellationToken );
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

        public async Task<bool> AllPreviousRanksCompleteAsync( Guid rankId, Guid userId, CancellationToken cancellationToken )
        {
            var rankForStatus = _dbContext.Set<Rank>().AsNoTracking().First( r => r.Id == rankId ).Index;
            var previousRankIds = await _dbContext.Set<Rank>().AsNoTracking().Where( r => r.Index < rankForStatus ).Select( r => r.Id ).ToArrayAsync( cancellationToken );
            var approvals = await _dbContext.Set<RankApproval>().AsNoTracking().Where( r => previousRankIds.Contains( r.RankId ) && r.UserId == userId && r.ApprovedAt.HasValue && r.PercentComplete == 100 ).Select( r => r.RankId ).Distinct().CountAsync( cancellationToken );
            return approvals == previousRankIds.Count();
        }

        public async Task<RecordCompletionResponse> DeleteRankStatusWithRelatedAsync( RankStatusUpdateModel rankForStatus, Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            var response = new RecordCompletionResponse();
            var rankStatus = await _dbContext.RankStatuses.FirstOrDefaultAsync( rs => rs.RankId == rankForStatus.RankId && rs.RankRequirementId == rankForStatus.RankRequirementId && rs.UserId == userIdForStatuses && !rs.RecalledByWarriorTs.HasValue && !rs.ReturnedTs.HasValue, cancellationToken );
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
            rankStatus.RecalledByWarriorTs = DateTime.UtcNow;
            var pocToDelete = await _dbContext.ProofOfCompletionAttachments.Where( a => a.RequirementId == rankForStatus.RankRequirementId && a.UserId == userIdForStatuses ).ToArrayAsync( cancellationToken );
            foreach ( var p in pocToDelete )
            {
                _dbContext.SetDeleted( p );
            }
            var crossesToDelete = await _dbContext.RankStatusCrosses.Where( c => c.RankId == rankForStatus.RankId
                                                                        && c.RankRequirementId == rankForStatus.RankRequirementId
                                                                        && c.UserId == userIdForStatuses ).ToArrayAsync( cancellationToken );
            foreach ( var c in crossesToDelete )
            {
                _dbContext.RankStatusCrosses.Remove( c );
            }
            var ringsToDelete = await _dbContext.RankStatusRings.Where( c => c.RankId == rankForStatus.RankId
                                                                        && c.RankRequirementId == rankForStatus.RankRequirementId
                                                                        && c.UserId == userIdForStatuses ).ToArrayAsync( cancellationToken );
            foreach ( var c in ringsToDelete )
            {
                _dbContext.RankStatusRings.Remove( c );
            }
            await _dbContext.SaveChangesAsync( cancellationToken );
            response.Success = true;
            return response;
        }

        public async Task<ProofOfCompletionAttachment> GetProofOfCompletionAttachmentByIdAsync( Guid attachmentId, CancellationToken cancellationToken )
        {
            return await _dbContext.ProofOfCompletionAttachments.AsNoTracking().SingleOrDefaultAsync( a => a.Id == attachmentId, cancellationToken );
        }

        public async Task SaveProofOfCompletionOneUseFileKeyAsync( Guid attachmentId, Guid fileKey, CancellationToken cancellationToken )
        {
            _dbContext.SingleUseFileDownloadKey.Add( new SingleUseFileDownloadKey() { AttachmentId = attachmentId, Key = fileKey } );
            await _dbContext.SaveChangesAsync( cancellationToken );
        }

        public async Task<Guid> AddProofOfCompletionAttachmentAsync( ProofOfCompletionAttachment entity, CancellationToken cancellationToken )
        {
            _dbContext.ProofOfCompletionAttachments.Add( entity );
            await _dbContext.SaveChangesAsync( cancellationToken );
            return entity.Id;
        }

        public async Task<ProofOfCompletionAttachment> GetAndConsumeProofOfCompletionByFileKeyAsync( Guid oneUseFileKey, CancellationToken cancellationToken )
        {
            var attachment = await _dbContext.ProofOfCompletionAttachments.AsNoTracking()
                .Where( poca => _dbContext.SingleUseFileDownloadKey.Any( a => a.Key == oneUseFileKey && a.AttachmentId == poca.Id ) ).SingleOrDefaultAsync( cancellationToken );
            if ( attachment == null )
                return null;
            var keyObject = await _dbContext.SingleUseFileDownloadKey.FindAsync( new object[] { oneUseFileKey }, cancellationToken );
            _dbContext.SingleUseFileDownloadKey.Remove( keyObject );
            await _dbContext.SaveChangesAsync( cancellationToken );
            return attachment;
        }

        public async Task<IEnumerable<MinimalCrossDetail>> GetCrossesForRankStatusAsync( Guid rankId, Guid requirementId, CancellationToken cancellationToken )
        {
            return await CrossesForRankReq( rankId, requirementId, cancellationToken );
        }

        public async Task<IEnumerable<MinimalGoalDetail>> GetAttachmentsForRankStatusAsync( Guid requirementId, Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            return await _dbContext.ProofOfCompletionAttachments.AsNoTracking().Where( r => r.RequirementId == requirementId && r.UserId == userIdForStatuses )
                .Select( r => new MinimalAttachmentDetail() { Id = r.Id } ).ToArrayAsync( cancellationToken );
        }

        public async Task<IEnumerable<MinimalRingDetail>> GetRingsForRankStatusAsync( Guid rankId, Guid requirementId, Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            return await _dbContext.RankStatusRings.AsNoTracking().Include( r => r.Ring )
                .Where( r => r.RankId == rankId && r.RankRequirementId == requirementId && r.UserId == userIdForStatuses )
                .Select( r => new MinimalRingDetail()
                {
                    Id = r.RingId,
                    Name = r.Ring.Name,
                    ImageUploaded = r.Ring.ImageUploaded,
                    ImageExtension = r.Ring.ImageExtension
                } ).ToArrayAsync( cancellationToken );
        }

        public async Task<RankApproval[]> GetPendingRankApprovalsWithRankAsync( Guid userId, CancellationToken cancellationToken )
        {
            return await _dbContext.RankApprovals.AsNoTracking().Include( ra => ra.Rank )
                .Where( ra => ra.UserId == userId && !ra.RecalledByWarriorTs.HasValue && !ra.ReturnedTs.HasValue && !ra.ApprovedAt.HasValue )
                .ToArrayAsync( cancellationToken );
        }

        public async Task<RankApproval[]> GetApprovalsForRankAsync( Guid rankId, Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            return await _dbContext.RankApprovals.AsNoTracking()
                .Where( ra => ra.RankId == rankId && ra.UserId == userIdForStatuses )
                .OrderByDescending( r => r.CompletedAt )
                .ToArrayAsync( cancellationToken );
        }

        public async Task<RankApproval> GetRankApprovalByIdAsync( Guid approvalRecordId, CancellationToken cancellationToken )
        {
            return await _dbContext.RankApprovals.FirstOrDefaultAsync( ra => ra.Id == approvalRecordId, cancellationToken );
        }

        public async Task<RankApproval> GetRankApprovalByIdWithRankAsync( Guid approvalRecordId, CancellationToken cancellationToken )
        {
            return await _dbContext.RankApprovals.Include( s => s.Rank )
                .FirstOrDefaultAsync( c => c.Id == approvalRecordId && !c.RecalledByWarriorTs.HasValue && !c.ReturnedTs.HasValue, cancellationToken );
        }

        public async Task<RankStatus[]> GetUnapprovedRankStatusesAsync( Guid rankId, Guid userId, CancellationToken cancellationToken )
        {
            return await _dbContext.RankStatuses
                .Where( rs => rs.RankId == rankId && rs.UserId == userId && !rs.GuardianCompleted.HasValue && !rs.RecalledByWarriorTs.HasValue && !rs.ReturnedTs.HasValue )
                .ToArrayAsync( cancellationToken );
        }

        public async Task<(RankRequirement[] Requirements, RankStatus[] Statuses)> GetPendingRequirementsWithStatusForApprovalAsync( Guid rankId, Guid userId, CancellationToken cancellationToken )
        {
            var statusEntries = await _dbContext.RankStatuses.AsNoTracking()
                .Where( rs => rs.RankId == rankId && rs.UserId == userId && !rs.GuardianCompleted.HasValue && !rs.RecalledByWarriorTs.HasValue && !rs.ReturnedTs.HasValue )
                .ToArrayAsync( cancellationToken );
            var requirementIds = statusEntries.Select( s => s.RankRequirementId ).Distinct().ToArray();
            var requirements = await _dbContext.RankRequirements.AsNoTracking()
                .Where( rr => rr.RankId == rankId && requirementIds.Contains( rr.Id ) )
                .ToArrayAsync( cancellationToken );
            return (requirements, statusEntries);
        }
    }
}
