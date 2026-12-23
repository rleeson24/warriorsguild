using System.Linq;
using WarriorsGuild.Data.Models.Payments;

namespace WarriorsGuild.DataAccess
{
    public interface IStripeWebhookRepository
    {
        IQueryable<StripeWebhookMessage> StripeWebhookMessages { get; }
        IQueryable<BillingAgreement> BillingAgreements { get; }
        IQueryable<BillingAgreement> BillingAgreementsWithPriceOption { get; }
        void Add( StripeWebhookMessage message );
        void Update( BillingAgreement billingAgreement );
    }

    public class StripeWebhookRepository : IStripeWebhookRepository
    {
        private readonly IGuildDbContext _dbContext;

        public StripeWebhookRepository( IGuildDbContext dbContext )
        {
            _dbContext = dbContext;
        }

        public IQueryable<StripeWebhookMessage> StripeWebhookMessages { get { return _dbContext.StripeWebhookMessages; } }
        public IQueryable<BillingAgreement> BillingAgreements { get { return _dbContext.BillingAgreements; } }
        public IQueryable<BillingAgreement> BillingAgreementsWithPriceOption { get { return Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.Include( _dbContext.BillingAgreements, ba => ba.PriceOption ); } }

        public void Add( StripeWebhookMessage message )
        {
            _dbContext.StripeWebhookMessages.Add( message );
        }

        public void Update( BillingAgreement billingAgreement )
        {
            _dbContext.Entry( billingAgreement ).State = Microsoft.EntityFrameworkCore.EntityState.Modified;
        }
    }
}
