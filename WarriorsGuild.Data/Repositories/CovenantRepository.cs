using System.Linq;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Data.Models.Ranks;
using WarriorsGuild.Data.Models.Ranks.Status;

namespace WarriorsGuild.DataAccess
{
    public interface ICovenantRepository
    {
        IQueryable<SignedCovenant> SignedCovenants { get; }
        IQueryable<RankRequirement> RankRequirements { get; }
        void Add( SignedCovenant covenant );
        void Add( RankStatus status );
    }

    public class CovenantRepository : ICovenantRepository
    {
        private readonly IGuildDbContext _dbContext;

        public CovenantRepository( IGuildDbContext dbContext )
        {
            _dbContext = dbContext;
        }

        public IQueryable<SignedCovenant> SignedCovenants { get { return _dbContext.SignedCovenants; } }
        public IQueryable<RankRequirement> RankRequirements { get { return _dbContext.RankRequirements; } }

        public void Add( SignedCovenant covenant )
        {
            _dbContext.SignedCovenants.Add( covenant );
        }

        public void Add( RankStatus status )
        {
            _dbContext.RankStatuses.Add( status );
        }
    }
}
