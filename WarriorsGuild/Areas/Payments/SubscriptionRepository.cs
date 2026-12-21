using Microsoft.EntityFrameworkCore;
using WarriorsGuild.Data.Models.Payments;
using WarriorsGuild.DataAccess;
using WarriorsGuild.Models.Payments;

namespace WarriorsGuild.Areas.Payments
{
    public interface ISubscriptionRepository
    {
        Task CreateSubscription( BillingAgreement ba, IEnumerable<UserSubscription> newSubscriptions, CancellationToken cancellationToken );
        Task<BillingAgreement?> GetBillingAgreement( Guid id, CancellationToken cancellationToken );
        MySubscription? GetMySubscription( string userId );
        Task<MySubscription?> GetMySubscriptionAsync( string userId, CancellationToken cancellationToken );
        Task<IEnumerable<UserSubscription>> GetUsersOnSubscriptionAsync( Guid billingAgreementId, CancellationToken cancellationToken );
        Task Unsubscribe( BillingAgreement billingAgreement, string userId, CancellationToken cancellationToken );
        Task AddUserToSubscription( string userId, Guid billingAgreementId, UserRole role, CancellationToken cancellationToken );
    }

    public class SubscriptionRepository : ISubscriptionRepository
    {
        private MySubscription? _mySubscription;

        private IGuildDbContext Db { get; }

        public SubscriptionRepository( IGuildDbContext db )
        {
            Db = db;
        }

        public MySubscription? GetMySubscription( string userId )
        {
            return GetMySubscriptionQueryable( userId ).FirstOrDefault();
        }

        public async Task<MySubscription?> GetMySubscriptionAsync( string userId, CancellationToken cancellationToken )
        {
            if ( _mySubscription == null )
            {
                _mySubscription = await GetMySubscriptionQueryable( userId ).FirstOrDefaultAsync( cancellationToken );
            }
            return _mySubscription;
        }

        public IQueryable<MySubscription> GetMySubscriptionQueryable( string userId )
        {
            return Db.BillingAgreements.Include( ba => ba.PriceOption ).Include( ba => ba.PriceOption.AdditionalWarriorPlan ).Include( ba => ba.PriceOption.AdditionalGuardianPlan ).Join( Db.UserSubscriptions.Where( us => us.UserId == new Guid( userId ) && !us.Revised.HasValue ),
                    ba => ba.Id,
                    us1 => us1.BillingAgreementId,
                    ( inner, outer ) => new MySubscription { UserSubscription = outer, BillingAgreement = inner } ).OrderByDescending( m => m.BillingAgreement.Created );
        }

        public async Task<BillingAgreement?> GetBillingAgreement( Guid id, CancellationToken cancellationToken )
        {
            return await Db.BillingAgreements.FindAsync( new object[] { id }, cancellationToken );
        }

        public async Task<IEnumerable<UserSubscription>> GetUsersOnSubscriptionAsync( Guid billingAgreementId, CancellationToken cancellationToken )
        {
            return await Db.UserSubscriptions.Where( us => us.BillingAgreementId == billingAgreementId && !us.Revised.HasValue && Db.Users.Any( u => u.Id == us.UserId.ToString() ) ).ToArrayAsync( cancellationToken );
        }

        public async Task CreateSubscription( BillingAgreement ba, IEnumerable<UserSubscription> newSubscriptions, CancellationToken cancellationToken )
        {
            Db.BillingAgreements.Add( ba );
            Db.UserSubscriptions.AddRange( newSubscriptions );

            await Db.SaveChangesAsync( cancellationToken );
        }

        public async Task AddUserToSubscription( string userId, Guid billingAgreementId, UserRole role, CancellationToken cancellationToken )
        {
            var userSub = new UserSubscription()
            {
                UserId = new Guid( userId ),
                BillingAgreementId = billingAgreementId,
                Role = role
            };
            Db.UserSubscriptions.Add( userSub );
            await Db.SaveChangesAsync( cancellationToken );
        }

        public async Task Unsubscribe( BillingAgreement billingAgreement, string userId, CancellationToken cancellationToken )
        {
            Db.Entry( billingAgreement ).CurrentValues.SetValues( new { NextPaymentDue = DateTime.UtcNow, Cancelled = DateTime.UtcNow } );
            //Db.UserSubscriptions.Where( s => s.BillingAgreementId == billingAgreement.Id ).ToList().ForEach( s => { s.Revised = DateTime.UtcNow; s.RevisedBy = new Guid( userId ); } );
            await Db.SaveChangesAsync( cancellationToken );
        }

        private bool BillingAgreementExists( Guid id )
        {
            return Db.BillingAgreements.AsNoTracking().Count( e => e.Id == id ) > 0;
        }
    }
}