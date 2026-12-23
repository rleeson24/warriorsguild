using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Data.Models.Crosses;
using WarriorsGuild.Data.Models.Crosses.Status;
using WarriorsGuild.Data.Models.Ranks;
using WarriorsGuild.DataAccess;

namespace WarriorsGuild.Crosses
{
    public interface ICrossRepository
    {
        IQueryable<Cross> Crosses { get; }
        IQueryable<CrossQuestion> CrossQuestions { get; }
        IQueryable<CrossAnswer> CrossAnswers { get; }
        IQueryable<CrossDay> CrossDays { get; }
        IQueryable<CrossDayAnswer> CrossDayAnswers { get; }
        IQueryable<CrossDayStatus> CrossDayStatuses { get; }
        IQueryable<CrossApproval> CrossApprovals { get; }
        IQueryable<CrossApproval> CrossApprovalsWithCross { get; }
        IQueryable<PinnedCross> PinnedCrosses { get; }
        IQueryable<PinnedCross> PinnedCrossesWithCross { get; }
        IQueryable<RankRequirementCross> RankCrosses { get; }

        void Add( Cross cross );
        void Add( CrossQuestion question );
        void Add( CrossAnswer answer );
        void Add( CrossDay day );
        void Add( CrossDayAnswer answer );
        void Add( CrossDayStatus status );
        void Add( CrossApproval approval );
        void Add( PinnedCross pinnedCross );
        void Remove( Cross cross );
        void Remove( CrossQuestion question );
        void Remove( CrossAnswer answer );
        void Remove( CrossDay day );
        void Remove( CrossDayAnswer answer );
        void Remove( PinnedCross pinnedCross );
        void Update( Cross cross );
        void Update( CrossQuestion question );
        void Update( CrossAnswer answer );
        void Update( CrossDay day );
        void Update( CrossApproval approval );
        Task<Cross> FindCrossAsync( Guid id, CancellationToken cancellationToken );
        Task<CrossApproval> FindApprovalAsync( int id, CancellationToken cancellationToken );
        Task<PinnedCross> FindPinnedCrossAsync( Guid userId, Guid crossId, CancellationToken cancellationToken );
    }

    public class CrossRepository : ICrossRepository
    {
        private IGuildDbContext _dbContext { get; }

        public CrossRepository( IGuildDbContext db )
        {
            _dbContext = db;
        }

        public IQueryable<Cross> Crosses { get { return _dbContext.Crosses; } }
        public IQueryable<CrossQuestion> CrossQuestions { get { return _dbContext.CrossQuestions; } }
        public IQueryable<CrossAnswer> CrossAnswers { get { return _dbContext.CrossAnswers; } }
        public IQueryable<CrossDay> CrossDays { get { return _dbContext.CrossDays; } }
        public IQueryable<CrossDayAnswer> CrossDayAnswers { get { return _dbContext.CrossDayAnswers; } }
        public IQueryable<CrossDayStatus> CrossDayStatuses { get { return _dbContext.CrossDayStatuses; } }
        public IQueryable<CrossApproval> CrossApprovals { get { return _dbContext.CrossApprovals; } }
        public IQueryable<CrossApproval> CrossApprovalsWithCross { get { return _dbContext.CrossApprovals.Include( c => c.Cross ); } }
        public IQueryable<PinnedCross> PinnedCrosses { get { return _dbContext.PinnedCrosses; } }
        public IQueryable<PinnedCross> PinnedCrossesWithCross { get { return _dbContext.PinnedCrosses.Include( p => p.Cross ); } }
        public IQueryable<RankRequirementCross> RankCrosses { get { return _dbContext.RankCrosses; } }

        public void Add( Cross cross )
        {
            _dbContext.Crosses.Add( cross );
        }

        public void Add( CrossQuestion question )
        {
            _dbContext.CrossQuestions.Add( question );
        }

        public void Add( CrossAnswer answer )
        {
            _dbContext.CrossAnswers.Add( answer );
        }

        public void Add( CrossDay day )
        {
            _dbContext.CrossDays.Add( day );
        }

        public void Add( CrossDayAnswer answer )
        {
            _dbContext.CrossDayAnswers.Add( answer );
        }

        public void Add( CrossDayStatus status )
        {
            _dbContext.CrossDayStatuses.Add( status );
        }

        public void Add( CrossApproval approval )
        {
            _dbContext.CrossApprovals.Add( approval );
        }

        public void Add( PinnedCross pinnedCross )
        {
            _dbContext.PinnedCrosses.Add( pinnedCross );
        }

        public void Remove( Cross cross )
        {
            _dbContext.Crosses.Remove( cross );
        }

        public void Remove( CrossQuestion question )
        {
            _dbContext.CrossQuestions.Remove( question );
        }

        public void Remove( CrossAnswer answer )
        {
            _dbContext.CrossAnswers.Remove( answer );
        }

        public void Remove( CrossDay day )
        {
            _dbContext.CrossDays.Remove( day );
        }

        public void Remove( CrossDayAnswer answer )
        {
            _dbContext.CrossDayAnswers.Remove( answer );
        }

        public void Remove( PinnedCross pinnedCross )
        {
            _dbContext.PinnedCrosses.Remove( pinnedCross );
        }

        public void Update( Cross cross )
        {
            _dbContext.Entry( cross ).State = EntityState.Modified;
        }

        public void Update( CrossQuestion question )
        {
            _dbContext.Entry( question ).CurrentValues.SetValues( question );
        }

        public void Update( CrossAnswer answer )
        {
            _dbContext.Entry( answer ).CurrentValues.SetValues( answer );
        }

        public void Update( CrossDay day )
        {
            _dbContext.Entry( day ).CurrentValues.SetValues( day );
        }

        public void Update( CrossApproval approval )
        {
            _dbContext.Entry( approval ).State = EntityState.Modified;
        }

        public Task<Cross> FindCrossAsync( Guid id, CancellationToken cancellationToken )
        {
            return _dbContext.Crosses.FindAsync( new object[] { id }, cancellationToken ).AsTask();
        }

        public Task<CrossApproval> FindApprovalAsync( int id, CancellationToken cancellationToken )
        {
            return _dbContext.CrossApprovals.FindAsync( new object[] { id }, cancellationToken ).AsTask();
        }

        public Task<PinnedCross> FindPinnedCrossAsync( Guid userId, Guid crossId, CancellationToken cancellationToken )
        {
            return _dbContext.PinnedCrosses.Include( p => p.Cross ).FirstOrDefaultAsync( p => p.UserId == userId && p.CrossId == crossId, cancellationToken );
        }
    }
}
