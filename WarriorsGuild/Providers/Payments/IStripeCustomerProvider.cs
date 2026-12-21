using WarriorsGuild.Data.Models.Payments;
using WarriorsGuild.Models.Payments;

namespace WarriorsGuild.Providers.Payments
{
    public interface IStripeCustomerProvider
    {
        Task<IEnumerable<PaymentMethodBase>> GetPaymentMethodsAsync( string customerId, CancellationToken cancellationToken );
        Task DeletePaymentMethod( string stripeCustomerId, string id, CancellationToken cancellationToken );
        Task<CardPaymentMethod> AddPaymentMethodAsync( string stripeCustomerId, string tokenId, CancellationToken cancellationToken );
        Task SetDefaultPaymentMethodAsync( string stripeCustomerId, string paymentSourceId, CancellationToken cancellationToken );
        Task<Tuple<String, PaymentMethodBase>> CreateAsync( string tokenId, string emailAddress, CancellationToken cancellationToken );
    }
}