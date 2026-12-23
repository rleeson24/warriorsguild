using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Data.Models.Crosses;
using WarriorsGuild.Data.Models.Ranks;
using WarriorsGuild.Data.Models.Ranks.Status;
using WarriorsGuild.Data.Models.Rings;
using WarriorsGuild.Data.Models.Rings.Status;
using WarriorsGuild.DataAccess;
using WarriorsGuild.DataAccess.Models;

namespace WarriorsGuild.Ranks
{
    public interface IRankRepository
    {
        IQueryable<Rank> Ranks { get; }
        IQueryable<Rank> RanksWithRequirements { get; }
        IQueryable<RankRequirement> RankRequirements { get; }
        IQueryable<RankStatus> RankStatuses { get; }
        IQueryable<RankApproval> RankApprovals { get; }
        IQueryable<RankApproval> RankApprovalsWithRank { get; }
        IQueryable<RankRequirementCross> RankCrosses { get; }
        IQueryable<RankRequirementCross> RankCrossesWithCross { get; }
        IQueryable<RankStatusCompletedCross> RankStatusCrosses { get; }
        IQueryable<RankStatusCompletedRing> RankStatusRings { get; }
        IQueryable<RankStatusCompletedRing> RankStatusRingsWithRing { get; }
        IQueryable<Cross> Crosses { get; }
        IQueryable<Ring> Rings { get; }
        IQueryable<CrossApproval> CrossApprovals { get; }
        IQueryable<RingApproval> RingApprovals { get; }

        void Add( Rank rank );
        void Add( RankRequirement requirement );
        void Add( RankStatus status );
        void Add( RankApproval approval );
        void Add( RankRequirementCross rankCross );
        void Remove( Rank rank );
        void Remove( RankRequirement requirement );
        void Remove( RankStatus status );
        void Remove( RankRequirementCross rankCross );
        void Remove( RankStatusCompletedCross rankStatusCross );
        void Remove( RankStatusCompletedRing rankStatusRing );
        void Update( Rank rank );
        void Update( RankStatus status );
        void Update( RankRequirement requirement );
        void SetDeleted( object entity );
        Task<Rank> FindRankAsync( Guid id, CancellationToken cancellationToken );
        Task<RankApproval> FindApprovalAsync( Guid id, CancellationToken cancellationToken );
    }

    public class RankRepository : IRankRepository
    {
        private IGuildDbContext _dbContext { get; }

        public RankRepository( IGuildDbContext db )
        {
            _dbContext = db;
        }

        public IQueryable<Rank> Ranks { get { return _dbContext.Ranks.AsNoTracking(); } }
        public IQueryable<Rank> RanksWithRequirements { get { return _dbContext.Ranks.AsNoTracking().Include( r => r.Requirements ); } }
        public IQueryable<RankRequirement> RankRequirements { get { return _dbContext.RankRequirements; } }
        public IQueryable<RankStatus> RankStatuses { get { return _dbContext.RankStatuses; } }
        public IQueryable<RankApproval> RankApprovals { get { return _dbContext.RankApprovals; } }
        public IQueryable<RankApproval> RankApprovalsWithRank { get { return _dbContext.RankApprovals.AsNoTracking().Include( ra => ra.Rank ); } }
        public IQueryable<RankRequirementCross> RankCrosses { get { return _dbContext.RankCrosses; } }
        public IQueryable<RankRequirementCross> RankCrossesWithCross { get { return _dbContext.RankCrosses.AsNoTracking().Include( r => r.Cross ); } }
        public IQueryable<RankStatusCompletedCross> RankStatusCrosses { get { return _dbContext.RankStatusCrosses; } }
        public IQueryable<RankStatusCompletedRing> RankStatusRings { get { return _dbContext.RankStatusRings; } }
        public IQueryable<RankStatusCompletedRing> RankStatusRingsWithRing { get { return _dbContext.RankStatusRings.AsNoTracking().Include( r => r.Ring ); } }
        public IQueryable<Cross> Crosses { get { return _dbContext.Crosses.AsNoTracking(); } }
        public IQueryable<Ring> Rings { get { return _dbContext.Rings.AsNoTracking(); } }
        public IQueryable<CrossApproval> CrossApprovals { get { return _dbContext.CrossApprovals.AsNoTracking(); } }
        public IQueryable<RingApproval> RingApprovals { get { return _dbContext.RingApprovals.AsNoTracking(); } }

        public void Add( Rank rank )
        {
            _dbContext.Ranks.Add( rank );
        }

        public void Add( RankRequirement requirement )
        {
            _dbContext.RankRequirements.Add( requirement );
        }

        public void Add( RankStatus status )
        {
            _dbContext.RankStatuses.Add( status );
        }

        public void Add( RankApproval approval )
        {
            _dbContext.RankApprovals.Add( approval );
        }

        public void Add( RankRequirementCross rankCross )
        {
            _dbContext.RankCrosses.Add( rankCross );
        }

        public void Remove( Rank rank )
        {
            _dbContext.Ranks.Remove( rank );
        }

        public void Remove( RankRequirement requirement )
        {
            _dbContext.RankRequirements.Remove( requirement );
        }

        public void Remove( RankStatus status )
        {
            _dbContext.RankStatuses.Remove( status );
        }

        public void Remove( RankRequirementCross rankCross )
        {
            _dbContext.RankCrosses.Remove( rankCross );
        }

        public void Remove( RankStatusCompletedCross rankStatusCross )
        {
            _dbContext.RankStatusCrosses.Remove( rankStatusCross );
        }

        public void Remove( RankStatusCompletedRing rankStatusRing )
        {
            _dbContext.RankStatusRings.Remove( rankStatusRing );
        }

        public void Update( Rank rank )
        {
            _dbContext.Entry( rank ).State = EntityState.Modified;
        }

        public void Update( RankStatus status )
        {
            _dbContext.Entry( status ).State = EntityState.Modified;
        }

        public void Update( RankRequirement requirement )
        {
            _dbContext.Entry( requirement ).CurrentValues.SetValues( requirement );
        }

        public void SetDeleted( object entity )
        {
            _dbContext.SetDeleted( entity );
        }

        public Task<Rank> FindRankAsync( Guid id, CancellationToken cancellationToken )
        {
            return _dbContext.Ranks.FindAsync( new object[] { id }, cancellationToken ).AsTask();
        }

        public Task<RankApproval> FindApprovalAsync( Guid id, CancellationToken cancellationToken )
        {
            return _dbContext.RankApprovals.FindAsync( new object[] { id }, cancellationToken ).AsTask();
        }
    }
}
