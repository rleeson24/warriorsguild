using System.Linq;
using WarriorsGuild.Data.Models.Payments;

namespace WarriorsGuild.DataAccess
{
    public interface IAddOnPriceOptionRepository
    {
        IQueryable<AddOnPriceOption> AddOnPriceOptions { get; }
        void Add( AddOnPriceOption addOnPriceOption );
    }

    public class AddOnPriceOptionRepository : IAddOnPriceOptionRepository
    {
        private readonly IGuildDbContext _dbContext;

        public AddOnPriceOptionRepository( IGuildDbContext dbContext )
        {
            _dbContext = dbContext;
        }

        public IQueryable<AddOnPriceOption> AddOnPriceOptions { get { return _dbContext.AddOnPriceOptions; } }

        public void Add( AddOnPriceOption addOnPriceOption )
        {
            _dbContext.AddOnPriceOptions.Add( addOnPriceOption );
        }
    }
}
