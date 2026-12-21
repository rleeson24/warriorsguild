using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using Stripe;
using WarriorsGuild.Areas.Payments.Models.Stripe;
using WarriorsGuild.Data.Models;
using WarriorsGuild.DataAccess;

namespace WarriorsGuild.Areas.Payments.Controllers
{
    [ApiController]
    [Route( "api/[controller]" )]
    [IgnoreAntiforgeryToken]
    public class StripeWebhookController : ControllerBase
    {
        private IGuildDbContext _dbContext;
        private readonly IConfiguration _config;

        public StripeWebhookController( IGuildDbContext dbContext,IConfiguration config )
        {
            _dbContext = dbContext;
            this._config = config;
        }

        // POST: api/StripeWebhookMessages
        [HttpPost]
        public async Task<IResult> PostStripeWebhookMessage( CancellationToken cancellationToken )
        {
            var json = await new StreamReader( Request.Body ).ReadToEndAsync( cancellationToken );

            var signingSecret = _config.GetValue<string>("Stripe:WebhookKey");
            try
            {
                var stripeEvent = EventUtility.ConstructEvent(
                    json,
                    Request.Headers[ "Stripe-Signature" ],
                    signingSecret
                );

                if ( await StripeWebhookMessageExists( stripeEvent.Id, cancellationToken ) )
                {
                    return Results.Ok();
                }

                // Handle the event
                if ( stripeEvent.Type == Events.PaymentIntentSucceeded )
                {
                    var paymentIntent = stripeEvent.Data.Object as PaymentIntent;
                    Console.WriteLine( "PaymentIntent was successful!" );
                }
                else if ( stripeEvent.Type == Events.PaymentMethodAttached )
                {
                    var paymentMethod = stripeEvent.Data.Object as PaymentMethod;
                    Console.WriteLine( "PaymentMethod was attached to a Customer!" );
                }
                else if ( stripeEvent.Type == Stripe.Events.CustomerSubscriptionDeleted )
                {
                    var sub = stripeEvent.Data.Object as Stripe.Subscription;
                    if ( sub != null )
                    {
                        var subscription = await _dbContext.BillingAgreements.FirstOrDefaultAsync( ba => ba.StripeSubscriptionId == sub.Id, cancellationToken );
                        if ( subscription != null && subscription.NextPaymentDue > DateTime.UtcNow )
                        {
                            subscription.NextPaymentDue = DateTime.UtcNow;
                            await _dbContext.SaveChangesAsync( cancellationToken );
                        }
                    }
                }
                else if ( stripeEvent.Type == Stripe.Events.InvoicePaymentSucceeded )
                {
                    var invoice = stripeEvent.Data.Object as Stripe.Invoice;
                    if ( invoice != null )
                    {
                        var subscription = await _dbContext.BillingAgreements.Include( ba => ba.PriceOption ).FirstOrDefaultAsync( ba => ba.StripeSubscriptionId == invoice.SubscriptionId, cancellationToken );
                        if ( subscription?.PriceOption != null )
                        {
                            subscription.LastPaid = DateTime.UtcNow;
                            subscription.NextPaymentDue = subscription.PriceOption.Frequency == Data.Models.Payments.Frequency.Monthly
                                                                ? subscription.NextPaymentDue.AddMonths( 1 )
                                                                : subscription.NextPaymentDue.AddYears( 1 );
                            await _dbContext.SaveChangesAsync( cancellationToken );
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
                stripeWebhookMessage.Received = DateTime.UtcNow;
                stripeWebhookMessage.LiveMode = stripeEvent.Livemode;

                _dbContext.StripeWebhookMessages.Add( stripeWebhookMessage );

                try
                {
                    await _dbContext.SaveChangesAsync( cancellationToken );
                }
                catch ( DbUpdateException )
                {
                    if ( await StripeWebhookMessageExists( stripeWebhookMessage.Id, cancellationToken ) )
                    {
                        return Results.Conflict();
                    }
                    else
                    {
                        throw;
                    }
                }
                return Results.Ok( new { Message = "success" } );
            }
            catch ( StripeException e )
            {
                return Results.BadRequest( new { Error = e.Message } );
            }
            catch ( Exception )
            {
                return Results.BadRequest( new { Error = "The webhook could not be processed." } );
            }
        }

        private async Task<bool> StripeWebhookMessageExists( string? id, CancellationToken cancellationToken )
        {
            return await _dbContext.StripeWebhookMessages.AnyAsync( e => e.Id == id, cancellationToken );
        }
    }
}