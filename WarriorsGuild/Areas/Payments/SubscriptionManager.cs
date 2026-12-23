using WarriorsGuild.Data.Models;
using WarriorsGuild.Data.Models.Payments;
using WarriorsGuild.DataAccess;
using WarriorsGuild.Helpers.Utilities;
using WarriorsGuild.Models.Payments;
using WarriorsGuild.Providers.Payments;
using WarriorsGuild.Providers.Payments.Mappers;

namespace WarriorsGuild.Areas.Payments
{
    public interface ISubscriptionManager
    {
        Task<BillingAgreement?> GetBillingAgreement( Guid id, CancellationToken cancellationToken );
        Task<MySubscription?> GetMySubscriptionAsync( string userId, CancellationToken cancellationToken );
        Task<IEnumerable<UserSubscription>> GetUsersOnSubscriptionAsync( Guid billingAgreementId, CancellationToken cancellationToken );

        Task<MySubscription> CreateSubscription( BillingViewModel request, ApplicationUser user, CancellationToken cancellationToken );
        Task Unsubscribe( BillingAgreement billingAgreement, string userId, CancellationToken cancellationToken );
        Task AddUserToSubscription( string userId, Guid billingAgreementId, UserRole role, CancellationToken cancellationToken );
    }

    public class SubscriptionManager : ISubscriptionManager
    {
        private ISubscriptionRepository SubscriptionRepo { get; }
        private IPriceOptionManager PriceOptionMgr { get; }
        private IQueryableExecutor Queries { get; }
        private IUnitOfWork Uow { get; }
        private IDateTimeProvider DateTimeProvider { get; }

        private IStripeSubscriptionProvider StripeSubscriptions { get; }
        public IDatabaseObjectMapper DboMapper { get; }

        public SubscriptionManager( ISubscriptionRepository subscriptionRepo, IPriceOptionManager priceOptionManager, IStripeSubscriptionProvider stripeSubscriptionProvider, IDatabaseObjectMapper dboMapper, IQueryableExecutor queries, IUnitOfWork uow, IDateTimeProvider dateTimeProvider )
        {
            SubscriptionRepo = subscriptionRepo;
            PriceOptionMgr = priceOptionManager;
            StripeSubscriptions = stripeSubscriptionProvider;
            DboMapper = dboMapper;
            Queries = queries;
            Uow = uow;
            DateTimeProvider = dateTimeProvider;
        }

        public async Task<MySubscription?> GetMySubscriptionAsync( string userId, CancellationToken cancellationToken )
        {
            var dbResult = await Queries.FirstOrDefaultAsync( GetMySubscriptionQueryable( userId ), cancellationToken );
            if ( dbResult != null && !dbResult.BillingAgreement.Cancelled.HasValue )
            {
                return dbResult;
            }
            else
            {
                return null;
            }
        }

        private IQueryable<MySubscription> GetMySubscriptionQueryable( string userId )
        {
            return SubscriptionRepo.BillingAgreementsWithPlans.Join( SubscriptionRepo.UserSubscriptions.Where( us => us.UserId == new Guid( userId ) && !us.Revised.HasValue ),
                    ba => ba.Id,
                    us1 => us1.BillingAgreementId,
                    ( inner, outer ) => new MySubscription { UserSubscription = outer, BillingAgreement = inner } ).OrderByDescending( m => m.BillingAgreement.Created );
        }

        public Task<BillingAgreement?> GetBillingAgreement( Guid id, CancellationToken cancellationToken )
        {
            return SubscriptionRepo.FindBillingAgreementAsync( id, cancellationToken );
        }

        public async Task<IEnumerable<UserSubscription>> GetUsersOnSubscriptionAsync( Guid billingAgreementId, CancellationToken cancellationToken )
        {
            return await Queries.ToArrayAsync( SubscriptionRepo.UserSubscriptions.Where( us => us.BillingAgreementId == billingAgreementId && !us.Revised.HasValue && SubscriptionRepo.Users.Any( u => u.Id == us.UserId.ToString() ) ), cancellationToken );
        }

        public async Task<MySubscription> CreateSubscription( BillingViewModel request, ApplicationUser user, CancellationToken cancellationToken )
        {
            var priceOption = await PriceOptionMgr.GetPriceOption( new Guid( request.BasePlanId ), cancellationToken );
            var currentSub = await Queries.FirstOrDefaultAsync( GetMySubscriptionQueryable( user.Id ), cancellationToken );
            if ( currentSub != null && !currentSub.BillingAgreement.Cancelled.HasValue )
            {
                await StripeSubscriptions.Unsubscribe( currentSub.BillingAgreement.StripeSubscriptionId, cancellationToken );
                await UnsubscribeAgreement( currentSub.BillingAgreement, user.Id, cancellationToken );
            }
            var plans = DboMapper.BuildPlanList( priceOption.StripePlanId, priceOption.AdditionalGuardianPlan.StripePlanId, priceOption.AdditionalWarriorPlan.StripePlanId, request.NumberOfAdditionalGuardians, request.NumberOfAdditionalWarriors );

            var stripeSubscriptionId = await StripeSubscriptions.Create( user, request.StripePaymentToken, plans, cancellationToken, priceOption.SetupFee );

            var ba = DboMapper.CreateBillingAgreement( priceOption.Frequency, priceOption, request.NumberOfAdditionalGuardians, request.NumberOfAdditionalWarriors, PaymentMethod.Stripe, stripeSubscriptionId );

            var newSubscriptions = new List<UserSubscription>();
            if ( currentSub != null )
            {
                var usersOnSubscription = await GetUsersOnSubscriptionAsync( currentSub.BillingAgreement.Id, cancellationToken );
                newSubscriptions.AddRange( DboMapper.UpdateBillingAgreementId( ba.Id, usersOnSubscription ) );
                foreach ( var us in usersOnSubscription )
                {
                    us.Revised = DateTimeProvider.GetCurrentDateTime();
                    us.RevisedBy = new Guid( user.Id );
                }
            }
            else
            {
                newSubscriptions.Add( DboMapper.CreateUserSubscription( user.Id, ba.Id, true, UserRole.Guardian ) );
                foreach ( var u in user.ChildUsers )
                {
                    newSubscriptions.Add( DboMapper.CreateUserSubscription( u.Id, ba.Id, false, UserRole.Warrior ) );
                }
            }

            SubscriptionRepo.Add( ba );
            SubscriptionRepo.AddRange( newSubscriptions );
            await Uow.SaveChangesAsync( cancellationToken );
            return new MySubscription()
            {
                BillingAgreement = ba,
                UserSubscription = newSubscriptions.Single( s => s.UserId == new Guid( user.Id ) )
            };
        }

        public async Task Unsubscribe( BillingAgreement billingAgreement, string userId, CancellationToken cancellationToken )
        {
            await StripeSubscriptions.Unsubscribe( billingAgreement.StripeSubscriptionId, cancellationToken );
            await UnsubscribeAgreement( billingAgreement, userId, cancellationToken );
        }

        public async Task AddUserToSubscription( string userId, Guid billingAgreementId, UserRole role, CancellationToken cancellationToken )
        {
            SubscriptionRepo.Add( new UserSubscription()
            {
                UserId = new Guid( userId ),
                BillingAgreementId = billingAgreementId,
                Role = role
            } );
            await Uow.SaveChangesAsync( cancellationToken );
        }

        private async Task UnsubscribeAgreement( BillingAgreement billingAgreement, string userId, CancellationToken cancellationToken )
        {
            billingAgreement.NextPaymentDue = DateTimeProvider.GetCurrentDateTime();
            billingAgreement.Cancelled = DateTimeProvider.GetCurrentDateTime();
            SubscriptionRepo.Update( billingAgreement );
            await Uow.SaveChangesAsync( cancellationToken );
        }
    }
}
