using Stripe;
using WarriorsGuild.Models.Payments;

namespace WarriorsGuild.Providers.Payments
{
    public interface IStripePlanProvider
    {
        Task<CreatePlanResponse> Create( SaveBillingPlanRequest request, CancellationToken cancellationToken );
        Task<StripeList<Stripe.Plan>> ListPlans( CancellationToken cancellationToken );
        Task<Stripe.Plan> Get( string id, CancellationToken cancellationToken );
        Task<UpdatePlanResponse> Update( UpdateBillingPlanRequest request, CancellationToken cancellationToken );
    }
}