using Microsoft.AspNetCore.Mvc;

namespace WarriorsGuild.Areas.Payments.Controllers
{
    [ApiController]
    [Route( "api/[controller]" )]
    [IgnoreAntiforgeryToken]
    public class StripeWebhookController : ControllerBase
    {
        private readonly IStripeWebhookProvider _stripeWebhookProvider;
        private readonly IConfiguration _config;

        public StripeWebhookController( IStripeWebhookProvider stripeWebhookProvider, IConfiguration config )
        {
            _stripeWebhookProvider = stripeWebhookProvider;
            this._config = config;
        }

        [HttpPost]
        public async Task<IResult> PostStripeWebhookMessage( CancellationToken cancellationToken )
        {
            var json = await new StreamReader( Request.Body ).ReadToEndAsync( cancellationToken );
            var signingSecret = _config.GetValue<string>( "Stripe:WebhookKey" );
            var result = await _stripeWebhookProvider.ProcessAsync( json, Request.Headers[ "Stripe-Signature" ], signingSecret, cancellationToken );
            if ( result.StatusCode == 200 && result.Body == null )
            {
                return Results.Ok();
            }
            if ( result.StatusCode == 200 )
            {
                return Results.Ok( result.Body );
            }
            if ( result.StatusCode == 409 )
            {
                return Results.Conflict();
            }
            return Results.BadRequest( result.Body );
        }
    }
}
