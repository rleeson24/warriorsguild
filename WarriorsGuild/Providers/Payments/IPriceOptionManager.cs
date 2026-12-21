using WarriorsGuild.Data.Models.Payments;
using WarriorsGuild.Models.Payments;

namespace WarriorsGuild.Providers.Payments
{
    public interface IPriceOptionManager
    {
        Task<IEnumerable<PriceOption>> ListPriceOptions( CancellationToken cancellationToken );
        Task<PriceOption?> GetPriceOption( Guid id, CancellationToken cancellationToken );
        Task Delete( PriceOption priceOption, CancellationToken cancellationToken );
        Task<PriceOption> Create( SavePriceOptionRequest request, CreateBillingPlanResponse createPlanResponse, CancellationToken cancellationToken );
        Task Update( SavePriceOptionRequest request, CancellationToken cancellationToken );
    }
}