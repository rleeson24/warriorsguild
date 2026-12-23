using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Data.Models.Payments;

namespace WarriorsGuild.DataAccess
{
    public interface IPriceOptionRepository
    {
        IQueryable<PriceOption> PriceOptions { get; }
        IQueryable<PriceOption> PriceOptionsWithPlans { get; }
        IQueryable<PriceOption> PriceOptionsWithPerks { get; }
        IQueryable<PriceOptionPerk> PriceOptionPerks { get; }
        IQueryable<AddOnPriceOption> AddOnPriceOptions { get; }
        void Add( PriceOption priceOption );
        void Add( PriceOptionPerk perk );
        void Remove( PriceOption priceOption );
        void Remove( PriceOptionPerk perk );
        void Update( PriceOption priceOption );
        Task<PriceOption> FindAsync( Guid id, CancellationToken cancellationToken );
    }

    public class PriceOptionRepository : IPriceOptionRepository
    {
        private readonly IGuildDbContext _dbContext;

        public PriceOptionRepository( IGuildDbContext dbContext )
        {
            _dbContext = dbContext;
        }

        public IQueryable<PriceOption> PriceOptions { get { return _dbContext.PriceOptions; } }
        public IQueryable<PriceOption> PriceOptionsWithPlans
        {
            get
            {
                return _dbContext.PriceOptions
                    .Include( p => p.AdditionalGuardianPlan )
                    .Include( p => p.AdditionalWarriorPlan )
                    .Include( p => p.Perks );
            }
        }
        public IQueryable<PriceOption> PriceOptionsWithPerks { get { return _dbContext.PriceOptions.Include( p => p.Perks ); } }
        public IQueryable<PriceOptionPerk> PriceOptionPerks { get { return _dbContext.PriceOptionPerks; } }
        public IQueryable<AddOnPriceOption> AddOnPriceOptions { get { return _dbContext.AddOnPriceOptions; } }

        public void Add( PriceOption priceOption )
        {
            _dbContext.PriceOptions.Add( priceOption );
        }

        public void Add( PriceOptionPerk perk )
        {
            _dbContext.PriceOptionPerks.Add( perk );
        }

        public void Remove( PriceOption priceOption )
        {
            _dbContext.PriceOptions.Remove( priceOption );
        }

        public void Remove( PriceOptionPerk perk )
        {
            _dbContext.PriceOptionPerks.Remove( perk );
        }

        public void Update( PriceOption priceOption )
        {
            _dbContext.Entry( priceOption ).State = EntityState.Modified;
        }

        public Task<PriceOption> FindAsync( Guid id, CancellationToken cancellationToken )
        {
            return _dbContext.PriceOptions.FindAsync( new object[] { id }, cancellationToken ).AsTask();
        }
    }
}
