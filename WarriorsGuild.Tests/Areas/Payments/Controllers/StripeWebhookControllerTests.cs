using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using NUnit.Framework;
using Stripe;
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Areas.Payments;
using WarriorsGuild.Areas.Payments.Controllers;
using WarriorsGuild.Data.Models.Payments;
using WarriorsGuild.DataAccess;
using static WarriorsGuild.Tests.TestHelpers;

namespace WarriorsGuild.Tests.Areas.Payments.Controllers
{
    [TestFixture]
    public class StripeWebhookControllerTests
    {
        private const string WebhookSecret = "test_secret";

        [Test]
        public async Task InvoicePaymentSucceeded_ExtendsNextPaymentDue_AndAReplayDoesNotExtendItAgain()
        {
            using ( var database = new SqliteGuildDatabase() )
            {
                var due = new DateTime( 2026, 1, 15, 0, 0, 0, DateTimeKind.Utc );
                var agreement = await SeedAgreement( database, "sub_monthly", Frequency.Monthly, due );
                var json = InvoiceEvent( "evt_monthly_1", "sub_monthly" );

                await Post( database, json );
                await database.Context.Entry( agreement ).ReloadAsync();
                Assert.AreEqual( due.AddMonths( 1 ), agreement.NextPaymentDue );

                await Post( database, json );
                await database.Context.Entry( agreement ).ReloadAsync();
                Assert.AreEqual( due.AddMonths( 1 ), agreement.NextPaymentDue );
                Assert.AreEqual( 1, await database.Context.StripeWebhookMessages.CountAsync() );
            }
        }

        [Test]
        public async Task InvoicePaymentSucceeded_YearlyFrequency_ExtendsNextPaymentDueByAYear()
        {
            using ( var database = new SqliteGuildDatabase() )
            {
                var due = new DateTime( 2026, 1, 15, 0, 0, 0, DateTimeKind.Utc );
                var agreement = await SeedAgreement( database, "sub_yearly", Frequency.Yearly, due );

                await Post( database, InvoiceEvent( "evt_yearly_1", "sub_yearly" ) );

                await database.Context.Entry( agreement ).ReloadAsync();
                Assert.AreEqual( due.AddYears( 1 ), agreement.NextPaymentDue );
            }
        }

        [Test]
        public async Task CustomerSubscriptionDeleted_ClampsAFutureDueDateToNow()
        {
            using ( var database = new SqliteGuildDatabase() )
            {
                var due = DateTime.UtcNow.AddDays( 20 );
                var agreement = await SeedAgreement( database, "sub_cancel", Frequency.Monthly, due );
                var before = DateTime.UtcNow;

                await Post( database, SubscriptionDeletedEvent( "evt_cancel_1", "sub_cancel" ) );

                await database.Context.Entry( agreement ).ReloadAsync();
                Assert.GreaterOrEqual( agreement.NextPaymentDue, before.AddSeconds( -1 ) );
                Assert.LessOrEqual( agreement.NextPaymentDue, DateTime.UtcNow.AddSeconds( 5 ) );
            }
        }

        private static async Task<BillingAgreement> SeedAgreement( SqliteGuildDatabase database, string subscriptionId, Frequency frequency, DateTime nextPaymentDue )
        {
            var price = new PriceOption
            {
                Description = "Guild",
                Frequency = frequency,
                Charge = 10,
                Currency = "usd"
            };
            var agreement = new BillingAgreement
            {
                Created = DateTime.UtcNow,
                LastPaid = nextPaymentDue.AddMonths( -1 ),
                NextPaymentDue = nextPaymentDue,
                StripeSubscriptionId = subscriptionId,
                PriceOption = price
            };
            database.Context.BillingAgreements.Add( agreement );
            await database.Context.SaveChangesAsync();
            return agreement;
        }

        private static async Task Post( SqliteGuildDatabase database, string json )
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection( new Dictionary<string, string>
                {
                    { "Stripe:WebhookKey", WebhookSecret }
                } )
                .Build();
            var provider = new StripeWebhookProvider(
                new StripeWebhookRepository( database.Context ),
                CreateQueryExecutor(),
                new UnitOfWork( database.Context ),
                new TestDateTimeProvider() );
            var controller = new StripeWebhookController( provider, config );
            var httpContext = new DefaultHttpContext();
            httpContext.Request.Body = new MemoryStream( Encoding.UTF8.GetBytes( json ) );
            httpContext.Request.Headers[ "Stripe-Signature" ] = Sign( json, WebhookSecret );
            controller.ControllerContext = new Microsoft.AspNetCore.Mvc.ControllerContext
            {
                HttpContext = httpContext
            };

            var result = await controller.PostStripeWebhookMessage( CancellationToken.None );

            var status = result as IStatusCodeHttpResult;
            Assert.IsNotNull( status );
            Assert.AreEqual( StatusCodes.Status200OK, status.StatusCode );
        }

        private static string InvoiceEvent( string eventId, string subscriptionId )
        {
            return EventJson( eventId, Events.InvoicePaymentSucceeded, "invoice", "in_" + subscriptionId, "\"subscription\": \"" + subscriptionId + "\"," );
        }

        private static string SubscriptionDeletedEvent( string eventId, string subscriptionId )
        {
            return EventJson( eventId, Events.CustomerSubscriptionDeleted, "subscription", subscriptionId, string.Empty );
        }

        private static string EventJson( string eventId, string eventType, string objectType, string objectId, string extraFields )
        {
            return "{"
                + "\"id\": \"" + eventId + "\","
                + "\"object\": \"event\","
                + "\"api_version\": \"" + StripeConfiguration.ApiVersion + "\","
                + "\"created\": 1600000000,"
                + "\"livemode\": false,"
                + "\"pending_webhooks\": 1,"
                + "\"request\": { \"id\": null, \"idempotency_key\": null },"
                + "\"type\": \"" + eventType + "\","
                + "\"data\": { \"object\": { \"id\": \"" + objectId + "\", \"object\": \"" + objectType + "\", " + extraFields + " \"customer\": \"cus_test\" } }"
                + "}";
        }

        private static string Sign( string json, string secret )
        {
            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var payload = timestamp.ToString() + "." + json;
            using ( var hmac = new HMACSHA256( Encoding.UTF8.GetBytes( secret ) ) )
            {
                var hash = hmac.ComputeHash( Encoding.UTF8.GetBytes( payload ) );
                var signature = BitConverter.ToString( hash ).Replace( "-", string.Empty ).ToLowerInvariant();
                return "t=" + timestamp + ",v1=" + signature;
            }
        }
    }
}
