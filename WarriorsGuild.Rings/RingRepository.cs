using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using WarriorsGuild.Data.Models.Ranks;
using WarriorsGuild.Data.Models.Rings;
using WarriorsGuild.Data.Models.Rings.Status;
using WarriorsGuild.DataAccess;
using WarriorsGuild.Models;
using WarriorsGuild.Rings.Models.Status;

namespace WarriorsGuild.Rings
{
    public interface IRingRepository
    {
        Task<Ring> AddAsync( Ring ring );
        Task AddStatusEntryAsync( RingStatusUpdateModel newValues, Guid userIdForStatuses );
        Task<Ring> DeleteRingAsync( Guid id );
        Task DeleteRingStatusAsync( RingStatus ringStatus );
        Task<Ring> GetAsync( Guid id, bool includeRequirements = false );
        Task<IEnumerable<RingRequirement>> GetRequirementsAsync( Guid id );
        Task<IEnumerable<RingStatus>> GetStatusesAsync( Guid id, Guid userIdForStatuses );
        Task<IEnumerable<Ring>> GetListAsync();
        Task<Ring> GetPublicAsync();
        IQueryable<RingStatus> RingStatuses();
        Task<RingStatus> GetRingStatusAsync( int id );
        Task MarkGuardianReviewedAsync( RingStatus existingChild );
        Task<PinnedRing> GetPinnedRing( Guid userIdForStatuses, Guid ringId );
        Task<IEnumerable<PinnedRing>> GetActivePinnedRings( Guid userIdForStatuses );
        Task<IEnumerable<PinnedRing>> GetPinnedRings( Guid userIdForStatuses );
        Task PinAsync( PinnedRing ring );
        Task UnpinAsync( PinnedRing ring );
        Task<RingStatus> PostRingStatusAsync( RingStatus ringStatus );
        Task UpdateAsync( Guid id, Ring existingRing );
        Task UpdateRequirementsAsync( Guid id, IEnumerable<RingRequirement> requirements, IEnumerable<RingRequirement> existingRequirements );
        Task SetHasImageAsync( Guid id, string fileExtension );
        Task SetHasGuideAsync( Guid id, string fileExtension );
        Task AddApprovalEntry( RingApproval approvalEntry );
        Task<IEnumerable<Ring>> GetCompletedAsync( Guid userIdForStatuses );
        Task<int> GetMaxIndexAsync();
        Task<RingStatus> GetRequirementStatusAsync( Guid ringId, Guid ringRequirementId, Guid userIdForStatuses );
        Task<IEnumerable<Ring>> UpdateRingOrderAsync( IEnumerable<GoalIndexEntry> request );
        Task<IEnumerable<MinimalGoalDetail>> GetAttachmentsForRingStatus( Guid requirementId, Guid userIdForStatuses );
        Task<RingApproval> GetLatestPendingOrApprovedApprovalForRingAsync( Guid ringId, Guid userId );
        Task<RingRequirement> GetRequirementAsync( Guid ringId, Guid requirementId );
        Task<IEnumerable<PendingApprovalDetail>> GetPendingApprovalDetailsAsync( Guid userId );
        Task<PendingApprovalDetail> GetPendingApprovalDetailByRingAsync( Guid userId, Guid ringId );
    }
    public class RingRepository : IRingRepository
    {
        private IGuildDbContext _dbContext { get; }

        public RingRepository( IGuildDbContext db )
        {
            _dbContext = db;
        }

        #region Rings
        public IQueryable Rings()
        {
            return _dbContext.Rings;
        }

        public async Task<IEnumerable<Ring>> GetListAsync()
        {
            //OrderBy must come after DefaultIfEmpty() or Linq does not respect it
            var rings = await _dbContext.Rings.AsNoTracking().OrderBy( r => r.Index ).ToArrayAsync();

            return rings;
        }

        public async Task<int> GetMaxIndexAsync()
        {
            var ringIndexes = from ring in _dbContext.Rings.AsNoTracking()
                              orderby ring.Index
                              select ring.Index;

            if ( ringIndexes.Any() )
            {
                return await ringIndexes.MaxAsync();
            }
            else
            {
                return 0;
            }
        }

        public async Task<Ring> GetPublicAsync()
        {
            return await _dbContext.Rings.AsNoTracking().OrderBy( r => r.Index ).FirstOrDefaultAsync();
        }

        public async Task<IEnumerable<RingRequirement>> GetRequirementsAsync( Guid id )
        {
            var result = await _dbContext.RingRequirements.AsNoTracking().Where( rr => rr.RingId == id ).OrderBy( rr => rr.Index ).ToArrayAsync();
            return result;
        }

        public async Task<IEnumerable<RingStatus>> GetStatusesAsync( Guid id, Guid userIdForStatuses )
        {
            var result = await _dbContext.RingStatuses.AsNoTracking().Where( rs => rs.RingId == id && rs.UserId == userIdForStatuses && !rs.RecalledByWarriorTs.HasValue && !rs.ReturnedTs.HasValue ).ToArrayAsync();
            return result;
        }

        public async Task<IEnumerable<Ring>> GetCompletedAsync( Guid userIdForStatuses )
        {
            return await _dbContext.RingApprovals.AsNoTracking().Include( ra => ra.Ring ).Where( ra => ra.ApprovedAt.HasValue && ra.UserId == userIdForStatuses ).Select( ra => ra.Ring ).ToArrayAsync();
        }

        public async Task<Ring> GetAsync( Guid id, bool includeRequirements = false )
        {
            var result = (IQueryable<Ring>)_dbContext.Rings;
            if ( includeRequirements ) result = result.Include( r => r.Requirements );
            return await result.FirstOrDefaultAsync( r => r.Id == id );
        }

        public async Task<IEnumerable<PinnedRing>> GetActivePinnedRings( Guid userIdForStatuses )
        {
            //var ringsQuery = Database.PinnedRings.Include( p => p.Ring ).Where( p => p.UserId == userIdForStatuses
            //                                        && !Database.RingApprovals.Any( a => a.RingId == p.Ring.Id && a.UserId == userIdForStatuses && a.ApprovedAt.HasValue ) );
            var pinnedRings = await (from p in _dbContext.PinnedRings.AsNoTrackingWithIdentityResolution().Include( p => p.Ring )
                                     join ringReq in _dbContext.RingRequirements on p.RingId equals ringReq.RingId into reqs
                                     from ringReq in reqs.DefaultIfEmpty()
                                     join status in _dbContext.RingStatuses.Where( a => a.UserId == userIdForStatuses && !a.RecalledByWarriorTs.HasValue && !a.ReturnedTs.HasValue ) on ringReq.Id equals status.RingRequirementId into reqStatuses
                                     from status in reqStatuses.DefaultIfEmpty()
                                     join approval in _dbContext.RingApprovals.Where( a => a.UserId == userIdForStatuses && !a.RecalledByWarriorTs.HasValue && !a.ReturnedTs.HasValue ) on p.RingId equals approval.RingId into approvals
                                     from approval in approvals.DefaultIfEmpty()
                                     where p.UserId == userIdForStatuses
                                     select new { p.Id, Ring = p, Req = ringReq, Status = status, Approval = approval }
                        ).ToArrayAsync();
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

        public async Task<IEnumerable<PinnedRing>> GetPinnedRings( Guid userIdForStatuses )
        {
            var pinnedRings = await (from p in _dbContext.PinnedRings.AsNoTracking().Include( p => p.Ring )
                                     where p.UserId == userIdForStatuses
                                     select p
                        ).ToArrayAsync();
            return pinnedRings;
        }

        public async Task<PinnedRing> GetPinnedRing( Guid userIdForStatuses, Guid ringId )
        {
            return await _dbContext.PinnedRings.FirstOrDefaultAsync( p => p.UserId == userIdForStatuses && p.RingId == ringId );
        }


        public async Task UpdateAsync( Guid id, Ring existingRing )
        {
            // Update parent
            //Database.Entry( existingRing ).CurrentValues.SetValues( existingRing );
            await _dbContext.SaveChangesAsync();
        }

        public async Task UpdateRequirementsAsync( Guid id, IEnumerable<RingRequirement> requirements, IEnumerable<RingRequirement> existingRequirements )
        {
            var trackedRequirements = existingRequirements.ToList();
            if ( trackedRequirements.Any( r => _dbContext.Entry( r ).State == EntityState.Detached ) )
            {
                trackedRequirements = await _dbContext.RingRequirements.Where( rr => rr.RingId == id ).ToListAsync();
            }

            // Delete children
            foreach ( var existingChild in trackedRequirements )
            {
                if ( !requirements.Any( c => c.Id == existingChild.Id ) )
                {
                    _dbContext.Entry( existingChild ).State = EntityState.Deleted;
                }
            }

            // Update and Insert children
            foreach ( var childModel in requirements )
            {
                var existingChild = trackedRequirements
                    .Where( c => c.Id == childModel.Id )
                    .SingleOrDefault();

                if ( existingChild != null )
                    // Update child
                    _dbContext.Entry( existingChild ).CurrentValues.SetValues( childModel );
                else
                {
                    _dbContext.RingRequirements.Add( childModel );
                }
            }

            await _dbContext.SaveChangesAsync();
        }

        public async Task<Ring> AddAsync( Ring ring )
        {
            _dbContext.Rings.Add( ring );

            await _dbContext.SaveChangesAsync();
            return ring;
        }

        public async Task PinAsync( PinnedRing ring )
        {
            if ( !PinnedRingExists( ring.UserId, ring.Ring.Id ) )
            {
                _dbContext.PinnedRings.Add( ring );
                await _dbContext.SaveChangesAsync();
            }
        }

        public async Task UnpinAsync( PinnedRing ring )
        {
            _dbContext.PinnedRings.Remove( ring );
            await _dbContext.SaveChangesAsync();
        }

        public async Task SetHasImageAsync( Guid ringId, string fileExtension )
        {
            var ring = await _dbContext.Rings.FindAsync( ringId );
            ring.ImageUploaded = DateTime.UtcNow;
            ring.ImageExtension = fileExtension;
            _dbContext.Entry( ring ).State = EntityState.Modified;
            await _dbContext.SaveChangesAsync();
        }

        public async Task SetHasGuideAsync( Guid ringId, string fileExtension )
        {
            var ring = await _dbContext.Rings.FindAsync( ringId );
            ring.GuideUploaded = DateTime.UtcNow;
            ring.GuideFileExtension = fileExtension;
            _dbContext.Entry( ring ).State = EntityState.Modified;
            await _dbContext.SaveChangesAsync();
        }

        public async Task<Ring> DeleteRingAsync( Guid id )
        {
            Ring ring = await _dbContext.Rings.FindAsync( id );
            if ( ring == null )
            {
                return null;
            }

            _dbContext.Rings.Remove( ring );
            await _dbContext.SaveChangesAsync();

            return ring;
        }

        private bool PinnedRingExists( Guid userId, Guid ringId )
        {
            return _dbContext.PinnedRings.AsNoTracking().Count( e => e.UserId == userId && e.RingId == ringId ) > 0;
        }
        #endregion

        #region Status
        public IQueryable<RingStatus> RingStatuses()
        {
            return _dbContext.RingStatuses.AsNoTracking();
        }

        public async Task<RingStatus> GetRingStatusAsync( int id )
        {
            return await _dbContext.RingStatuses.FindAsync( id );
        }

        //public async Task<RingStatus> GetRingStatusAsync( Guid ringId, Guid requirementId, Guid userId )
        //{
        //    return await Database.RingStatuses.FirstOrDefaultAsync( rs => rs.RingId == ringId
        //                                                     && rs.RingRequirementId == requirementId
        //                                                     && rs.UserId == userId && !rs.RecalledByWarriorTs.HasValue && !rs.ReturnedTs.HasValue );
        //}

        public async Task AddStatusEntryAsync( RingStatusUpdateModel newValues, Guid userIdForStatuses )
        {
            var status = new RingStatus();
            status.RingId = newValues.RingId;
            status.RingRequirementId = newValues.RingRequirementId;
            status.WarriorCompleted = DateTime.UtcNow;
            status.UserId = userIdForStatuses;
            _dbContext.RingStatuses.Add( status );
            await _dbContext.SaveChangesAsync();
        }

        public async Task MarkGuardianReviewedAsync( RingStatus existingChild )
        {
            existingChild.GuardianCompleted = DateTime.UtcNow;
            _dbContext.Entry( existingChild ).State = EntityState.Modified;
            await _dbContext.SaveChangesAsync();
        }

        public async Task<RingStatus> PostRingStatusAsync( RingStatus ringStatus )
        {
            _dbContext.RingStatuses.Add( ringStatus );
            await _dbContext.SaveChangesAsync();
            return ringStatus;
        }

        public async Task DeleteRingStatusAsync( RingStatus ringStatus )
        {
            _dbContext.RingStatuses.Remove( ringStatus );
            await _dbContext.SaveChangesAsync();
        }

        public async Task AddApprovalEntry( RingApproval approvalEntry )
        {
            _dbContext.RingApprovals.Add( approvalEntry );
            await _dbContext.SaveChangesAsync();
        }

        private bool RingStatusExists( int id )
        {
            return _dbContext.RingStatuses.AsNoTracking().Count( e => e.Id == id ) > 0;
        }

        #endregion

        public async Task<RingStatus> GetRequirementStatusAsync( Guid ringId, Guid ringRequirementId, Guid userIdForStatuses )
        {
            return await _dbContext.RingStatuses.AsNoTracking().FirstOrDefaultAsync( rs => rs.RingId == ringId
                                                             && rs.RingRequirementId == ringRequirementId
                                                             && rs.UserId == userIdForStatuses && !rs.RecalledByWarriorTs.HasValue && !rs.ReturnedTs.HasValue );
        }

        public async Task<IEnumerable<Ring>> UpdateRingOrderAsync( IEnumerable<GoalIndexEntry> request )
        {
            var allRings = _dbContext.Rings.ToArray();
            foreach ( var ring in request )
            {
                var ringToShift = allRings.First( r => r.Id == ring.Id );
                _dbContext.Entry( ringToShift ).Entity.Index = ring.Index;
            }
            await _dbContext.SaveChangesAsync();
            return _dbContext.Rings.AsNoTracking();
        }

        public async Task<IEnumerable<MinimalGoalDetail>> GetAttachmentsForRingStatus( Guid requirementId, Guid userIdForStatuses )
        {
            return await _dbContext.ProofOfCompletionAttachments.AsNoTracking().Where( r => r.RequirementId == requirementId && r.UserId == userIdForStatuses )
                                                .Select( r => new MinimalAttachmentDetail() { Id = r.Id } ).ToArrayAsync();
        }

        public async Task<RingApproval> GetLatestPendingOrApprovedApprovalForRingAsync( Guid ringId, Guid userId )
        {
            return await _dbContext.RingApprovals.AsNoTracking().Where( ra => ra.UserId == userId && ra.RingId == ringId && !ra.RecalledByWarriorTs.HasValue && !ra.ReturnedTs.HasValue )
                .OrderByDescending( r => r.ApprovedAt )
                .FirstOrDefaultAsync();
        }

        public async Task<RingRequirement> GetRequirementAsync( Guid ringId, Guid requirementId )
        {
            return await _dbContext.RingRequirements.AsNoTracking().SingleOrDefaultAsync( rr => rr.RingId == ringId && rr.Id == requirementId );
        }

        public async Task<IEnumerable<PendingApprovalDetail>> GetPendingApprovalDetailsAsync( Guid userId )
        {
            var approvalRecords = await _dbContext.RingApprovals.AsNoTracking().Include( ra => ra.Ring )
                .Where( ra => ra.UserId == userId && !ra.RecalledByWarriorTs.HasValue && !ra.ReturnedTs.HasValue && !ra.ApprovedAt.HasValue )
                .ToArrayAsync();
            var response = new List<PendingApprovalDetail>();
            foreach ( var ar in approvalRecords )
            {
                var requirements = _dbContext.RingRequirements.AsNoTracking().Where( r => r.RingId == ar.RingId );
                var statusEntries = _dbContext.RingStatuses.AsNoTracking().Where( rs => rs.RingId == ar.RingId && rs.UserId == userId && !rs.GuardianCompleted.HasValue && !rs.RecalledByWarriorTs.HasValue && !rs.ReturnedTs.HasValue );
                var pendingRequirements = await requirements.Where( rr => statusEntries.Any( se => se.RingRequirementId == rr.Id ) ).ToArrayAsync();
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

        public async Task<PendingApprovalDetail> GetPendingApprovalDetailByRingAsync( Guid userId, Guid ringId )
        {
            var approval = await _dbContext.RingApprovals.AsNoTracking().Include( ra => ra.Ring )
                .Where( ra => ra.UserId == userId && ra.RingId == ringId && !ra.RecalledByWarriorTs.HasValue && !ra.ReturnedTs.HasValue )
                .FirstOrDefaultAsync();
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
    }
}