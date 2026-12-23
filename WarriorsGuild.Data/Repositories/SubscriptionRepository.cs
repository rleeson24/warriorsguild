using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Data.Models.Payments;
using WarriorsGuild.DataAccess;

namespace WarriorsGuild.DataAccess
{
    public interface ISubscriptionRepository
    {
        IQueryable<BillingAgreement> BillingAgreements { get; }
        IQueryable<BillingAgreement> BillingAgreementsWithPlans { get; }
        IQueryable<UserSubscription> UserSubscriptions { get; }
        IQueryable<ApplicationUser> Users { get; }

        void Add( BillingAgreement billingAgreement );
        void Add( UserSubscription userSubscription );
        void AddRange( IEnumerable<UserSubscription> userSubscriptions );
        void Update( BillingAgreement billingAgreement );
        Task<BillingAgreement> FindBillingAgreementAsync( Guid id, CancellationToken cancellationToken );
    }

    public class SubscriptionRepository : ISubscriptionRepository
    {
        private IGuildDbContext Db { get; }

        public SubscriptionRepository( IGuildDbContext db )
        {
            Db = db;
        }

        public IQueryable<BillingAgreement> BillingAgreements { get { return Db.BillingAgreements; } }
        public IQueryable<BillingAgreement> BillingAgreementsWithPlans
        {
            get
            {
                return Db.BillingAgreements
                    .Include( ba => ba.PriceOption )
                    .Include( ba => ba.PriceOption.AdditionalWarriorPlan )
                    .Include( ba => ba.PriceOption.AdditionalGuardianPlan );
            }
        }
        public IQueryable<UserSubscription> UserSubscriptions { get { return Db.UserSubscriptions; } }
        public IQueryable<ApplicationUser> Users { get { return Db.Users; } }

        public void Add( BillingAgreement billingAgreement )
        {
            Db.BillingAgreements.Add( billingAgreement );
        }

        public void Add( UserSubscription userSubscription )
        {
            Db.UserSubscriptions.Add( userSubscription );
        }

        public void AddRange( IEnumerable<UserSubscription> userSubscriptions )
        {
            Db.UserSubscriptions.AddRange( userSubscriptions );
        }

        public void Update( BillingAgreement billingAgreement )
        {
            Db.Entry( billingAgreement ).State = EntityState.Modified;
        }

        public Task<BillingAgreement> FindBillingAgreementAsync( Guid id, CancellationToken cancellationToken )
        {
            return Db.BillingAgreements.FindAsync( new object[] { id }, cancellationToken ).AsTask();
        }
    }
}
