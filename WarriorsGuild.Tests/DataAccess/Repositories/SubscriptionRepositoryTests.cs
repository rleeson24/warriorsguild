using AutoFixture;
using NUnit.Framework;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Data.Models.Payments;
using WarriorsGuild.DataAccess;
using WarriorsGuild.Models.Payments;

namespace WarriorsGuild.Tests.DataAccess.Repositories
{
    [TestFixture]
    public class SubscriptionRepositoryTests
    {
        protected Fixture _fixture = new Fixture();
        private Guid USER_ID = Guid.NewGuid();

        [Test]
        public async Task BillingAgreementsWithPlans_IncludesThePriceOption()
        {
            using ( var database = new SqliteGuildDatabase() )
            {
                var repository = new SubscriptionRepository( database.Context );
                var price = new PriceOption { Description = "Guild", Frequency = Frequency.Monthly, Charge = 10, Currency = "usd" };
                var agreement = new BillingAgreement { Created = DateTime.UtcNow, PriceOption = price, StripeSubscriptionId = "sub_1" };
                database.Context.BillingAgreements.Add( agreement );
                await database.Context.SaveChangesAsync();

                var loaded = repository.BillingAgreementsWithPlans.Single();

                Assert.AreEqual( agreement.Id, loaded.Id );
                Assert.IsNotNull( loaded.PriceOption );
                Assert.AreEqual( price.Id, loaded.PriceOption.Id );
            }
        }

        [Test]
        public async Task UserSubscriptions_ReturnsTheStoredRows()
        {
            using ( var database = new SqliteGuildDatabase() )
            {
                var repository = new SubscriptionRepository( database.Context );
                var agreement = new BillingAgreement { Created = DateTime.UtcNow, StripeSubscriptionId = "sub_1" };
                database.Context.BillingAgreements.Add( agreement );
                await database.Context.SaveChangesAsync();
                var subscription = new UserSubscription { UserId = USER_ID, BillingAgreementId = agreement.Id };
                repository.Add( subscription );
                await database.Context.SaveChangesAsync();

                Assert.AreEqual( 1, repository.UserSubscriptions.Count() );
                Assert.AreEqual( USER_ID, repository.UserSubscriptions.Single().UserId );
            }
        }

        [Test]
        public async Task AddAndAddRange_StageChangesWithoutSaving()
        {
            using ( var database = new SqliteGuildDatabase() )
            {
                var repository = new SubscriptionRepository( database.Context );
                var agreement = _fixture.Build<BillingAgreement>().Without( b => b.PriceOption ).Create();
                var subscriptions = _fixture.Build<UserSubscription>().CreateMany( 2 ).ToArray();

                repository.Add( agreement );
                repository.AddRange( subscriptions );

                Assert.AreEqual( 0, database.Context.BillingAgreements.Count() );
                await database.Context.SaveChangesAsync();
                Assert.AreEqual( 1, database.Context.BillingAgreements.Count() );
                Assert.AreEqual( 2, database.Context.UserSubscriptions.Count() );
            }
        }

        [Test]
        public async Task FindBillingAgreementAsync_ReturnsTheTrackedAgreement()
        {
            using ( var database = new SqliteGuildDatabase() )
            {
                var repository = new SubscriptionRepository( database.Context );
                var agreement = new BillingAgreement { Created = DateTime.UtcNow, StripeSubscriptionId = "sub_1" };
                database.Context.BillingAgreements.Add( agreement );
                await database.Context.SaveChangesAsync();

                var found = await repository.FindBillingAgreementAsync( agreement.Id, CancellationToken.None );

                Assert.AreEqual( agreement.Id, found.Id );
            }
        }
    }
}
