using Microsoft.AspNetCore.Identity;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Data.Models.Payments;

namespace WarriorsGuild.Providers.Payments
{
    public class CustomerManager : ICustomerManager
    {
        private IStripeCustomerProvider StripeCustomers { get; }

        public CustomerManager( IStripeCustomerProvider stripeCustomers )
        {
            StripeCustomers = stripeCustomers;
        }

        public async Task<IEnumerable<PaymentMethodBase>> GetPaymentMethods( String stripeCustomerId, CancellationToken cancellationToken )
        {
            return await StripeCustomers.GetPaymentMethodsAsync( stripeCustomerId, cancellationToken );
        }

        public async Task DeletePaymentMethod( string stripeCustomerId, string id, CancellationToken cancellationToken )
        {
            await StripeCustomers.DeletePaymentMethod( stripeCustomerId, id, cancellationToken );
        }

        public async Task<PaymentMethodBase> AddPaymentMethod( ApplicationUser user, string tokenId, UserManager<ApplicationUser> userManager, CancellationToken cancellationToken )
        {
            if ( String.IsNullOrEmpty( user.StripeCustomerId ) )
            {
                var newCustomer = await StripeCustomers.CreateAsync( tokenId, user.Email, cancellationToken );
                user.StripeCustomerId = newCustomer.Item1;
                await userManager.UpdateAsync( user );
                return newCustomer.Item2;
            }
            else
            {
                return await StripeCustomers.AddPaymentMethodAsync( user.StripeCustomerId, tokenId, cancellationToken );
            }
        }

        public async Task SetDefaultPaymentMethod( string stripeCustomerId, string id, CancellationToken cancellationToken )
        {
            await StripeCustomers.SetDefaultPaymentMethodAsync( stripeCustomerId, id, cancellationToken );
        }
    }
}