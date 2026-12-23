using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Data.Models.Rings;
using WarriorsGuild.Data.Models.Rings.Status;
using WarriorsGuild.DataAccess;

namespace WarriorsGuild.Rings
{
    public interface IRingRepository
    {
        IQueryable<Ring> Rings { get; }
        IQueryable<Ring> RingsWithRequirements { get; }
        IQueryable<RingRequirement> RingRequirements { get; }
        IQueryable<RingStatus> RingStatuses { get; }
        IQueryable<RingApproval> RingApprovals { get; }
        IQueryable<RingApproval> RingApprovalsWithRing { get; }
        IQueryable<PinnedRing> PinnedRings { get; }
        IQueryable<PinnedRing> PinnedRingsWithRing { get; }
        IQueryable<WarriorsGuild.DataAccess.Models.RankStatusCompletedRing> RankStatusRings { get; }

        void Add( Ring ring );
        void Add( RingRequirement requirement );
        void Add( RingStatus status );
        void Add( RingApproval approval );
        void Add( PinnedRing pinnedRing );
        void Remove( Ring ring );
        void Remove( RingRequirement requirement );
        void Remove( RingStatus status );
        void Remove( PinnedRing pinnedRing );
        void Update( Ring ring );
        void Update( RingStatus status );
        void Update( RingRequirement requirement );
        void Update( RingApproval approval );
        Task<Ring> FindRingAsync( Guid id, CancellationToken cancellationToken );
        Task<RingStatus> FindStatusAsync( int id, CancellationToken cancellationToken );
        Task<RingApproval> FindApprovalAsync( Guid id, CancellationToken cancellationToken );
        Task<PinnedRing> FindPinnedRingAsync( Guid userId, Guid ringId, CancellationToken cancellationToken );
    }

    public class RingRepository : IRingRepository
    {
        private IGuildDbContext _dbContext { get; }

        public RingRepository( IGuildDbContext db )
        {
            _dbContext = db;
        }

        public IQueryable<Ring> Rings { get { return _dbContext.Rings; } }
        public IQueryable<Ring> RingsWithRequirements { get { return _dbContext.Rings.Include( r => r.Requirements ); } }
        public IQueryable<RingRequirement> RingRequirements { get { return _dbContext.RingRequirements; } }
        public IQueryable<RingStatus> RingStatuses { get { return _dbContext.RingStatuses; } }
        public IQueryable<RingApproval> RingApprovals { get { return _dbContext.RingApprovals; } }
        public IQueryable<RingApproval> RingApprovalsWithRing { get { return _dbContext.RingApprovals.Include( ra => ra.Ring ); } }
        public IQueryable<PinnedRing> PinnedRings { get { return _dbContext.PinnedRings; } }
        public IQueryable<PinnedRing> PinnedRingsWithRing { get { return _dbContext.PinnedRings.Include( p => p.Ring ); } }
        public IQueryable<WarriorsGuild.DataAccess.Models.RankStatusCompletedRing> RankStatusRings { get { return _dbContext.RankStatusRings; } }

        public void Add( Ring ring )
        {
            _dbContext.Rings.Add( ring );
        }

        public void Add( RingRequirement requirement )
        {
            _dbContext.RingRequirements.Add( requirement );
        }

        public void Add( RingStatus status )
        {
            _dbContext.RingStatuses.Add( status );
        }

        public void Add( RingApproval approval )
        {
            _dbContext.RingApprovals.Add( approval );
        }

        public void Add( PinnedRing pinnedRing )
        {
            _dbContext.PinnedRings.Add( pinnedRing );
        }

        public void Remove( Ring ring )
        {
            _dbContext.Rings.Remove( ring );
        }

        public void Remove( RingRequirement requirement )
        {
            _dbContext.RingRequirements.Remove( requirement );
        }

        public void Remove( RingStatus status )
        {
            _dbContext.RingStatuses.Remove( status );
        }

        public void Remove( PinnedRing pinnedRing )
        {
            _dbContext.PinnedRings.Remove( pinnedRing );
        }

        public void Update( Ring ring )
        {
            _dbContext.Entry( ring ).State = EntityState.Modified;
        }

        public void Update( RingStatus status )
        {
            _dbContext.Entry( status ).State = EntityState.Modified;
        }

        public void Update( RingRequirement requirement )
        {
            _dbContext.Entry( requirement ).CurrentValues.SetValues( requirement );
        }

        public void Update( RingApproval approval )
        {
            _dbContext.Entry( approval ).State = EntityState.Modified;
        }

        public Task<Ring> FindRingAsync( Guid id, CancellationToken cancellationToken )
        {
            return _dbContext.Rings.FindAsync( new object[] { id }, cancellationToken ).AsTask();
        }

        public Task<RingStatus> FindStatusAsync( int id, CancellationToken cancellationToken )
        {
            return _dbContext.RingStatuses.FindAsync( new object[] { id }, cancellationToken ).AsTask();
        }

        public Task<RingApproval> FindApprovalAsync( Guid id, CancellationToken cancellationToken )
        {
            return _dbContext.RingApprovals.FindAsync( new object[] { id }, cancellationToken ).AsTask();
        }

        public Task<PinnedRing> FindPinnedRingAsync( Guid userId, Guid ringId, CancellationToken cancellationToken )
        {
            return _dbContext.PinnedRings.FirstOrDefaultAsync( p => p.UserId == userId && p.RingId == ringId, cancellationToken );
        }
    }
}
