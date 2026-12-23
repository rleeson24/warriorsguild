using Stripe;
using WarriorsGuild.Data.Models.Payments;
using WarriorsGuild.DataAccess;
using WarriorsGuild.Helpers.Utilities;

namespace WarriorsGuild.Areas.Payments
{
    public interface IStripeWebhookProvider
    {
        Task<StripeWebhookProcessResult> ProcessAsync( string json, string signatureHeader, string signingSecret, CancellationToken cancellationToken );
    }

    public class StripeWebhookProcessResult
    {
        public int StatusCode { get; set; }
        public object Body { get; set; }
    }

    public class StripeWebhookProvider : IStripeWebhookProvider
    {
        private readonly IStripeWebhookRepository _repo;
        private readonly IQueryableExecutor _queries;
        private readonly IUnitOfWork _uow;
        private readonly IDateTimeProvider _dateTimeProvider;

        public StripeWebhookProvider( IStripeWebhookRepository repo, IQueryableExecutor queries, IUnitOfWork uow, IDateTimeProvider dateTimeProvider )
        {
            _repo = repo;
            _queries = queries;
            _uow = uow;
            _dateTimeProvider = dateTimeProvider;
        }

        public async Task<StripeWebhookProcessResult> ProcessAsync( string json, string signatureHeader, string signingSecret, CancellationToken cancellationToken )
        {
            try
            {
                var stripeEvent = EventUtility.ConstructEvent( json, signatureHeader, signingSecret );

                if ( await StripeWebhookMessageExists( stripeEvent.Id, cancellationToken ) )
                {
                    return new StripeWebhookProcessResult { StatusCode = 200 };
                }

                if ( stripeEvent.Type == Events.PaymentIntentSucceeded )
                {
                    var paymentIntent = stripeEvent.Data.Object as PaymentIntent;
                    Console.WriteLine( "PaymentIntent was successful!" );
                }
                else if ( stripeEvent.Type == Events.PaymentMethodAttached )
                {
                    var paymentMethod = stripeEvent.Data.Object as Stripe.PaymentMethod;
                    Console.WriteLine( "PaymentMethod was attached to a Customer!" );
                }
                else if ( stripeEvent.Type == Stripe.Events.CustomerSubscriptionDeleted )
                {
                    var sub = stripeEvent.Data.Object as Stripe.Subscription;
                    if ( sub != null )
                    {
                        var subscription = await _queries.FirstOrDefaultAsync( _repo.BillingAgreements.Where( ba => ba.StripeSubscriptionId == sub.Id ), cancellationToken );
                        if ( subscription != null && subscription.NextPaymentDue > _dateTimeProvider.GetCurrentDateTime() )
                        {
                            subscription.NextPaymentDue = _dateTimeProvider.GetCurrentDateTime();
                            _repo.Update( subscription );
                        }
                    }
                }
                else if ( stripeEvent.Type == Stripe.Events.InvoicePaymentSucceeded )
                {
                    var invoice = stripeEvent.Data.Object as Stripe.Invoice;
                    if ( invoice != null )
                    {
                        var subscription = await _queries.FirstOrDefaultAsync( _repo.BillingAgreementsWithPriceOption.Where( ba => ba.StripeSubscriptionId == invoice.SubscriptionId ), cancellationToken );
                        if ( subscription?.PriceOption != null )
                        {
                            subscription.LastPaid = _dateTimeProvider.GetCurrentDateTime();
                            subscription.NextPaymentDue = subscription.PriceOption.Frequency == Frequency.Monthly
                                                                ? subscription.NextPaymentDue.AddMonths( 1 )
                                                                : subscription.NextPaymentDue.AddYears( 1 );
                            _repo.Update( subscription );
                        }
                    }
                }
                else
                {
                    Console.WriteLine( "Unhandled event type: {0}", stripeEvent.Type );
                }

                var stripeWebhookMessage = new StripeWebhookMessage();
                stripeWebhookMessage.Id = stripeEvent.Id;
                stripeWebhookMessage.StripeEvent = json;
                stripeWebhookMessage.EventType = stripeEvent.Type;
                stripeWebhookMessage.Received = _dateTimeProvider.GetCurrentDateTime();
                stripeWebhookMessage.LiveMode = stripeEvent.Livemode;

                _repo.Add( stripeWebhookMessage );

                try
                {
                    await _uow.SaveChangesAsync( cancellationToken );
                }
                catch ( Exception )
                {
                    if ( await StripeWebhookMessageExists( stripeWebhookMessage.Id, cancellationToken ) )
                    {
                        return new StripeWebhookProcessResult { StatusCode = 409 };
                    }
                    else
                    {
                        throw;
                    }
                }
                return new StripeWebhookProcessResult { StatusCode = 200, Body = new { Message = "success" } };
            }
            catch ( StripeException e )
            {
                return new StripeWebhookProcessResult { StatusCode = 400, Body = new { Error = e.Message } };
            }
            catch ( Exception )
            {
                return new StripeWebhookProcessResult { StatusCode = 400, Body = new { Error = "The webhook could not be processed." } };
            }
        }

        private Task<bool> StripeWebhookMessageExists( string? id, CancellationToken cancellationToken )
        {
            return _queries.AnyAsync( _repo.StripeWebhookMessages.Where( e => e.Id == id ), cancellationToken );
        }
    }
}
