using WarriorsGuild.Models.Payments;

namespace WarriorsGuild.Providers.Payments
{
    public interface IBillingPlanManager
    {
        Task<CreateBillingPlanResponse> CreateBillingPlan( SavePriceOptionRequest request, CancellationToken cancellationToken );
        Task<CreateStripeBillingPlanResponse> CreateStripeBillingPlan( SavePriceOptionRequest request, CancellationToken cancellationToken );
    }
}