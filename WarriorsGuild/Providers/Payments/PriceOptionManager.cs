using WarriorsGuild.Areas.Payments.Mappers;
using WarriorsGuild.Data.Models.Payments;
using WarriorsGuild.DataAccess;
using WarriorsGuild.Helpers.Utilities;
using WarriorsGuild.Models.Payments;

namespace WarriorsGuild.Providers.Payments
{
    public class PriceOptionManager : IPriceOptionManager
    {
        private IPriceOptionRepository Repo { get; }
        private IQueryableExecutor Queries { get; }
        private IUnitOfWork Uow { get; }
        private IDateTimeProvider DateTimeProvider { get; }
        private readonly ILogger<PriceOptionManager> logger;

        private IStripePlanProvider StripeProvider { get; }
        private IPriceOptionMapper PriceOptionMapper { get; }
        private IBillingPlanRequestMapper BillingPlanRequestMapper { get; }

        public PriceOptionManager( IPriceOptionRepository repo, IQueryableExecutor queries, IUnitOfWork uow, IDateTimeProvider dateTimeProvider, IStripePlanProvider stripePlanProvider, IPriceOptionMapper priceOptionMapper, IBillingPlanRequestMapper billingPlanRequestMapper, ILogger<PriceOptionManager> logger )
        {
            Repo = repo;
            Queries = queries;
            Uow = uow;
            DateTimeProvider = dateTimeProvider;
            StripeProvider = stripePlanProvider;
            PriceOptionMapper = priceOptionMapper;
            BillingPlanRequestMapper = billingPlanRequestMapper;
            this.logger = logger;
        }

        public async Task<IEnumerable<PriceOption>> ListPriceOptions( CancellationToken cancellationToken )
        {
            var options = await Queries.ToArrayAsync( Repo.PriceOptionsWithPlans.Where( po => !po.Voided.HasValue ), cancellationToken );

            foreach ( var option in options )
            {
                if ( option.Perks != null )
                {
                    option.Perks = option.Perks.OrderBy( perk => perk.Index ).ToList();
                }
            }

            var stripePlans = await StripeProvider.ListPlans( cancellationToken );

            var plans = options.Select( b => SetStripeDetails( b, stripePlans ) );
            return plans;
        }

        public async Task<PriceOption?> GetPriceOption( Guid id, CancellationToken cancellationToken )
        {
            PriceOption? plan = null;
            var option = await Queries.SingleOrDefaultAsync( Repo.PriceOptionsWithPlans.Where( po => po.Id == id && !po.Voided.HasValue ), cancellationToken );
            if ( option?.Perks != null )
            {
                option.Perks = option.Perks.OrderBy( perk => perk.Index ).ToList();
            }

            if ( option != null )
            {
                var stripePlan = await StripeProvider.Get( option.StripePlanId, cancellationToken );

                plan = SetStripeDetails( option, new[] { stripePlan } );
            }
            return plan;
        }

        private PriceOption SetStripeDetails( PriceOption r, IEnumerable<Stripe.Plan> stripePlans )
        {
            var primaryPlan = stripePlans.FirstOrDefault( p => p.Id == r.StripePlanId );
            if ( primaryPlan != null )
            {
                r.StripeStatus = primaryPlan.Active ? BillingPlanState.Active : BillingPlanState.Inactive;
                r.Stripe = new StripeDetail();
                r.Stripe.Active = primaryPlan.Active;
                r.Stripe.Name = primaryPlan.Product.Name;
                r.Stripe.Amount = primaryPlan.Amount != null ? primaryPlan.Amount.Value / 100 : 0;
                r.Stripe.Frequency = MapToFrequency( primaryPlan.Interval );
                r.TrialPeriodLength = (int?)primaryPlan.TrialPeriodDays / (MapToFrequency( primaryPlan.Interval ) == Frequency.Monthly ? 30 : 365);
            }
            if ( r.AdditionalGuardianPlan != null )
            {
                var addlGuardianPlan = stripePlans.FirstOrDefault( p => p.Id == r.AdditionalGuardianPlan.StripePlanId );
                if ( addlGuardianPlan != null )
                {
                    r.AdditionalGuardianPlan.Stripe = new StripeDetail();
                    r.AdditionalGuardianPlan.Stripe.Active = addlGuardianPlan.Active;
                    r.AdditionalGuardianPlan.Stripe.Name = addlGuardianPlan.Product.Name;
                    r.AdditionalGuardianPlan.Stripe.Amount = addlGuardianPlan.Amount != null ? addlGuardianPlan.Amount.Value / 100 : 0;
                    r.AdditionalGuardianPlan.Stripe.Frequency = MapToFrequency( addlGuardianPlan.Interval );
                    r.AdditionalGuardianPlan.TrialPeriodLength = (int?)addlGuardianPlan.TrialPeriodDays / (MapToFrequency( addlGuardianPlan.Interval ) == Frequency.Monthly ? 30 : 365);
                }
            }
            if ( r.AdditionalWarriorPlan != null )
            {
                var addlWarriorPlan = stripePlans.FirstOrDefault( p => p.Id == r.AdditionalWarriorPlan.StripePlanId );
                if ( addlWarriorPlan != null )
                {
                    r.AdditionalWarriorPlan.Stripe = new StripeDetail();
                    r.AdditionalWarriorPlan.Stripe.Active = addlWarriorPlan.Active;
                    r.AdditionalWarriorPlan.Stripe.Name = addlWarriorPlan.Product.Name;
                    r.AdditionalWarriorPlan.Stripe.Amount = addlWarriorPlan.Amount != null ? addlWarriorPlan.Amount.Value / 100 : 0;
                    r.AdditionalWarriorPlan.Stripe.Frequency = MapToFrequency( addlWarriorPlan.Interval );
                    r.AdditionalWarriorPlan.TrialPeriodLength = (int?)addlWarriorPlan.TrialPeriodDays / (MapToFrequency( addlWarriorPlan.Interval ) == Frequency.Monthly ? 30 : 365);
                }
            }

            return r;
        }

        public async Task Delete( PriceOption priceOption, CancellationToken cancellationToken )
        {
            if ( String.IsNullOrEmpty( priceOption.StripePlanId ) )
            {
                Repo.Remove( priceOption );
            }
            else
            {
                await StripeProvider.Update( BillingPlanRequestMapper.CreateUpdateBillingPlanRequest( priceOption.StripePlanId, priceOption.StripeProductId, BillingPlanState.Inactive ), cancellationToken );
                if ( priceOption.AdditionalGuardianPlan != null )
                {
                    await StripeProvider.Update( BillingPlanRequestMapper.CreateUpdateBillingPlanRequest( priceOption.AdditionalGuardianPlan.StripePlanId, priceOption.AdditionalGuardianPlan.StripeProductId, BillingPlanState.Inactive ), cancellationToken );
                }
                if ( priceOption.AdditionalWarriorPlan != null )
                {
                    await StripeProvider.Update( BillingPlanRequestMapper.CreateUpdateBillingPlanRequest( priceOption.AdditionalWarriorPlan.StripePlanId, priceOption.AdditionalWarriorPlan.StripeProductId, BillingPlanState.Inactive ), cancellationToken );
                }
                priceOption.Voided = DateTimeProvider.GetCurrentDateTime();
                Repo.Update( priceOption );
            }

            await Uow.SaveChangesAsync( cancellationToken );
        }

        private Frequency MapToFrequency( string? interval )
        {
            switch ( interval )
            {
                case "month":
                    return Frequency.Monthly;
                case "year":
                    return Frequency.Yearly;
                default:
                    return Frequency.Unknown;
            }
        }

        public async Task<PriceOption> Create( SavePriceOptionRequest request, CreateBillingPlanResponse createPlanResponse, CancellationToken cancellationToken )
        {
            var priceOption = new PriceOption();
            priceOption.Description = request.Description;
            priceOption.Charge = request.Charge;
            priceOption.Currency = request.Currency;
            priceOption.Frequency = request.Frequency;
            priceOption.HasTrialPeriod = request.HasTrialPeriod;
            priceOption.NumberOfGuardians = request.NumberOfGuardians;
            priceOption.NumberOfWarriors = request.NumberOfWarriors;
            priceOption.Perks = request.Perks;
            priceOption.SetupFee = request.SetupFee;
            priceOption.Show = request.Show;
            priceOption.TrialPeriodLength = request.TrialPeriodLength;

            var paymentResponse = !String.IsNullOrEmpty( createPlanResponse.StripeResponse.BasePlanId );
            if ( !paymentResponse )
            {
                logger.LogError( "Stripe Plan not created", "An unexpected error occurred and the Stripe plan was not created", request, createPlanResponse );
            }

            priceOption.StripePlanId = createPlanResponse.StripeResponse.BasePlanId;
            priceOption.StripeProductId = createPlanResponse.StripeResponse.BaseProductId;
            priceOption.StripeStatus = !String.IsNullOrEmpty( priceOption.StripePlanId ) ? BillingPlanState.Created : BillingPlanState.Incomplete;
            if ( !String.IsNullOrEmpty( createPlanResponse.StripeResponse.AdditionalGuardianPlanId ) )
            {
                var addlGuardianPlan = await Queries.FirstOrDefaultAsync( Repo.AddOnPriceOptions.Where( o => o.StripePlanId == createPlanResponse.StripeResponse.AdditionalGuardianPlanId ), cancellationToken );
                if ( addlGuardianPlan != null )
                {
                    priceOption.AdditionalGuardianPlan = addlGuardianPlan;
                }
                else
                {
                    priceOption.AdditionalGuardianPlan = PriceOptionMapper.CreateGuardianAddOnPriceOption( request.Frequency, request.AdditionalGuardianCharge, request.Currency, 1, priceOption.TrialPeriodLength, createPlanResponse.StripeResponse.AdditionalGuardianPlanId, createPlanResponse.StripeResponse.AdditionalGuardianProductId );
                }
            }
            if ( !String.IsNullOrEmpty( createPlanResponse.StripeResponse.AdditionalWarriorPlanId ) )
            {
                var addlWarriorPlan = await Queries.FirstOrDefaultAsync( Repo.AddOnPriceOptions.Where( o => o.StripePlanId == createPlanResponse.StripeResponse.AdditionalWarriorPlanId ), cancellationToken );
                if ( addlWarriorPlan != null )
                {
                    priceOption.AdditionalWarriorPlan = addlWarriorPlan;
                }
                else
                {
                    priceOption.AdditionalWarriorPlan = PriceOptionMapper.CreateWarriorAddOnPriceOption( request.Frequency, request.AdditionalWarriorCharge, request.Currency, 1, priceOption.TrialPeriodLength, createPlanResponse.StripeResponse.AdditionalWarriorPlanId, createPlanResponse.StripeResponse.AdditionalWarriorProductId );
                }
            }
            priceOption.StripeStatus = BillingPlanState.Created;

            Repo.Add( priceOption );
            await Uow.SaveChangesAsync( cancellationToken );

            return priceOption;
        }

        public async Task Update( SavePriceOptionRequest request, CancellationToken cancellationToken )
        {
            var existingParent = await Queries.SingleOrDefaultAsync( Repo.PriceOptionsWithPerks.Where( p => p.Id == request.Id ), cancellationToken );
            if ( existingParent != null )
            {
                foreach ( var existingChild in existingParent.Perks.ToArray() )
                {
                    Repo.Remove( existingChild );
                }
                existingParent.Perks.Clear();

                foreach ( var childModel in request.Perks )
                {
                    Repo.Add( childModel );
                }

                existingParent.ModifiedDate = DateTimeProvider.GetCurrentDateTime();
                existingParent.Description = request.Description;
                existingParent.Charge = request.Charge;
                existingParent.Currency = request.Currency;
                existingParent.Frequency = request.Frequency;
                existingParent.HasTrialPeriod = request.HasTrialPeriod;
                existingParent.NumberOfGuardians = request.NumberOfGuardians;
                existingParent.NumberOfWarriors = request.NumberOfWarriors;
                existingParent.SetupFee = request.SetupFee;
                existingParent.Show = request.Show;
                existingParent.TrialPeriodLength = request.TrialPeriodLength;
                Repo.Update( existingParent );

                await Uow.SaveChangesAsync( cancellationToken );
            }
        }
    }
}
