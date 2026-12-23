using AutoFixture;
using Moq;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Areas.Payments;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Data.Models.Payments;
using WarriorsGuild.DataAccess;
using WarriorsGuild.Helpers.Utilities;
using WarriorsGuild.Models.Payments;
using WarriorsGuild.Providers.Payments;
using WarriorsGuild.Providers.Payments.Mappers;
using static WarriorsGuild.Tests.TestHelpers;

namespace WarriorsGuild.Tests.Providers.Payments
{
    [TestFixture]
    public class SubscriptionManagerTests
    {
        protected Fixture _fixture = new Fixture();
        private Guid USER_ID = Guid.NewGuid();
        private MockRepository mockRepository;

        private Mock<ISubscriptionRepository> mockSubscriptionRepo;
        private Mock<IPriceOptionManager> mockPriceOptionManager;
        private Mock<IStripeSubscriptionProvider> mockStripeSubscriptionProvider;
        private Mock<IDatabaseObjectMapper> mockDatabaseObjectMapper;
        private Mock<IUnitOfWork> mockUnitOfWork;
        private Mock<IDateTimeProvider> mockDateTimeProvider;

        [SetUp]
        public void SetUp()
        {
            this.mockRepository = new MockRepository( MockBehavior.Strict );

            this.mockSubscriptionRepo = this.mockRepository.Create<ISubscriptionRepository>();
            this.mockPriceOptionManager = this.mockRepository.Create<IPriceOptionManager>();
            this.mockStripeSubscriptionProvider = this.mockRepository.Create<IStripeSubscriptionProvider>();
            this.mockDatabaseObjectMapper = this.mockRepository.Create<IDatabaseObjectMapper>();
            this.mockUnitOfWork = this.mockRepository.Create<IUnitOfWork>();
            this.mockDateTimeProvider = this.mockRepository.Create<IDateTimeProvider>();
        }

        [TearDown]
        public void TearDown()
        {
            this.mockRepository.VerifyAll();
        }

        private SubscriptionManager CreateManager()
        {
            return new SubscriptionManager(
                this.mockSubscriptionRepo.Object,
                this.mockPriceOptionManager.Object,
                this.mockStripeSubscriptionProvider.Object,
                this.mockDatabaseObjectMapper.Object,
                CreateQueryExecutor(),
                this.mockUnitOfWork.Object,
                this.mockDateTimeProvider.Object );
        }

        [Test]
        public async Task GetMySubscription_When_the_object_from_the_repo_is_null_Returns_null()
        {
            var unitUnderTest = CreateManager();
            mockSubscriptionRepo.Setup( m => m.BillingAgreementsWithPlans ).Returns( CreateAsyncQueryable( Array.Empty<BillingAgreement>() ) );
            mockSubscriptionRepo.Setup( m => m.UserSubscriptions ).Returns( CreateAsyncQueryable( Array.Empty<UserSubscription>() ) );

            var result = await unitUnderTest.GetMySubscriptionAsync( USER_ID.ToString(), CancellationToken.None );

            Assert.IsNull( result );
        }

        [Test]
        public async Task GetMySubscription_When_billing_agreement_is_not_cancelled_The_object_from_the_repo_is_returned()
        {
            var unitUnderTest = CreateManager();
            var ba = _fixture.Build<BillingAgreement>().With( b => b.Cancelled, (DateTime?)null ).Create();
            var us = _fixture.Build<UserSubscription>().With( s => s.UserId, USER_ID ).With( s => s.BillingAgreementId, ba.Id ).With( s => s.Revised, (DateTime?)null ).Create();
            mockSubscriptionRepo.Setup( m => m.BillingAgreementsWithPlans ).Returns( CreateAsyncQueryable( new[] { ba } ) );
            mockSubscriptionRepo.Setup( m => m.UserSubscriptions ).Returns( CreateAsyncQueryable( new[] { us } ) );

            var result = await unitUnderTest.GetMySubscriptionAsync( USER_ID.ToString(), CancellationToken.None );

            Assert.IsInstanceOf<MySubscription>( result );
            Assert.AreSame( ba, result.BillingAgreement );
            Assert.AreSame( us, result.UserSubscription );
        }

        [Test]
        public async Task GetMySubscription_When_billing_agreement_is_cancelled_Null_is_returned()
        {
            var unitUnderTest = CreateManager();
            var ba = _fixture.Build<BillingAgreement>().With( b => b.Cancelled, DateTime.UtcNow ).Create();
            var us = _fixture.Build<UserSubscription>().With( s => s.UserId, USER_ID ).With( s => s.BillingAgreementId, ba.Id ).With( s => s.Revised, (DateTime?)null ).Create();
            mockSubscriptionRepo.Setup( m => m.BillingAgreementsWithPlans ).Returns( CreateAsyncQueryable( new[] { ba } ) );
            mockSubscriptionRepo.Setup( m => m.UserSubscriptions ).Returns( CreateAsyncQueryable( new[] { us } ) );

            var result = await unitUnderTest.GetMySubscriptionAsync( USER_ID.ToString(), CancellationToken.None );

            Assert.IsNull( result );
        }

        [Test]
        public async Task CreateSubscription_Given_the_user_has_an_active_subscription()
        {
            var unitUnderTest = CreateManager();
            var request = _fixture.Build<BillingViewModel>().With( p => p.BasePlanId, Guid.NewGuid().ToString() ).Create();
            String userId = USER_ID.ToString();
            var childUsers = _fixture.Build<ApplicationUser>().With( u => u.ChildUsers, (List<ApplicationUser>)null ).CreateMany( 5 ).ToArray();
            var user = _fixture.Build<ApplicationUser>().With( u => u.Id, userId ).With( u => u.ChildUsers, childUsers ).Create();
            var subscriptionId = "asdfasfssadfsdf";

            var po = _fixture.Build<PriceOption>().With( p => p.StripePlanId, Guid.NewGuid().ToString() )
                                                            .With( p => p.AdditionalGuardianPlan, _fixture.Build<AddOnPriceOption>().With( p => p.StripePlanId, Guid.NewGuid().ToString() ).Create() )
                                                            .With( p => p.AdditionalWarriorPlan, _fixture.Build<AddOnPriceOption>().With( p => p.StripePlanId, Guid.NewGuid().ToString() ).Create() ).Create();
            mockPriceOptionManager.Setup( m => m.GetPriceOption( It.Is<Guid>( g => g.ToString() == request.BasePlanId ), It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( po ) );

            var existingBa = _fixture.Build<BillingAgreement>().With( b => b.Cancelled, (DateTime?)null ).Create();
            var existingUs = _fixture.Build<UserSubscription>().With( s => s.UserId, USER_ID ).With( s => s.BillingAgreementId, existingBa.Id ).With( s => s.Revised, (DateTime?)null ).Create();
            mockSubscriptionRepo.Setup( m => m.BillingAgreementsWithPlans ).Returns( CreateAsyncQueryable( new[] { existingBa } ) );

            var associatedSubscriptions = _fixture.Build<UserSubscription>().With( s => s.BillingAgreementId, existingBa.Id ).With( s => s.Revised, (DateTime?)null ).CreateMany( 8 ).ToArray();
            associatedSubscriptions[ 0 ] = existingUs;
            mockSubscriptionRepo.Setup( m => m.UserSubscriptions ).Returns( CreateAsyncQueryable( associatedSubscriptions ) );
            mockSubscriptionRepo.Setup( m => m.Users ).Returns( CreateAsyncQueryable( associatedSubscriptions.Select( s => new ApplicationUser { Id = s.UserId.ToString() } ) ) );

            mockStripeSubscriptionProvider.Setup( m => m.Unsubscribe( existingBa.StripeSubscriptionId, It.IsAny<CancellationToken>() ) ).Returns( Task.CompletedTask );
            mockDateTimeProvider.Setup( m => m.GetCurrentDateTime() ).Returns( DateTime.UtcNow );
            mockSubscriptionRepo.Setup( m => m.Update( existingBa ) );
            mockUnitOfWork.Setup( m => m.SaveChangesAsync( It.IsAny<CancellationToken>() ) ).ReturnsAsync( 1 );

            var pricePlanListDefinition = new Dictionary<string, int>();
            mockDatabaseObjectMapper.Setup( m => m.BuildPlanList( po.StripePlanId,
                                                                    po.AdditionalGuardianPlan.StripePlanId,
                                                                    po.AdditionalWarriorPlan.StripePlanId,
                                                                    request.NumberOfAdditionalGuardians,
                                                                    request.NumberOfAdditionalWarriors ) ).Returns( pricePlanListDefinition );
            mockStripeSubscriptionProvider.Setup( m => m.Create( user, request.StripePaymentToken, pricePlanListDefinition, It.IsAny<CancellationToken>(), po.SetupFee ) ).Returns( Task.FromResult( subscriptionId ) );

            var ba = _fixture.Build<BillingAgreement>().Create();
            mockDatabaseObjectMapper.Setup( m => m.CreateBillingAgreement( po.Frequency, po, request.NumberOfAdditionalGuardians, request.NumberOfAdditionalWarriors, PaymentMethod.Stripe, subscriptionId ) ).Returns( ba );

            var newSubscriptions = _fixture.Build<UserSubscription>().CreateMany( 5 ).ToArray();
            newSubscriptions.Skip( 2 ).First().UserId = USER_ID;
            mockDatabaseObjectMapper.Setup( m => m.UpdateBillingAgreementId( ba.Id, It.IsAny<IEnumerable<UserSubscription>>() ) ).Returns( newSubscriptions );
            mockSubscriptionRepo.Setup( m => m.Add( ba ) );
            mockSubscriptionRepo.Setup( m => m.AddRange( newSubscriptions ) );

            var result = await unitUnderTest.CreateSubscription( request, user, It.IsAny<CancellationToken>() );

            mockStripeSubscriptionProvider.Verify( m => m.Unsubscribe( existingBa.StripeSubscriptionId, It.IsAny<CancellationToken>() ), Times.Once() );
            Assert.AreSame( ba, result.BillingAgreement );
            Assert.AreSame( newSubscriptions.Skip( 2 ).First(), result.UserSubscription );
        }

        [Test]
        public async Task CreateSubscription_Given_the_user_has_a_canceled_subscription()
        {
            var unitUnderTest = CreateManager();
            var request = _fixture.Build<BillingViewModel>().With( p => p.BasePlanId, Guid.NewGuid().ToString() ).Create();
            String userId = USER_ID.ToString();
            var childUsers = _fixture.Build<ApplicationUser>().With( u => u.ChildUsers, (List<ApplicationUser>)null ).CreateMany( 5 ).ToArray();
            var user = _fixture.Build<ApplicationUser>().With( u => u.Id, userId ).With( u => u.ChildUsers, childUsers ).Create();
            var subscriptionId = "asdfasfssadfsdf";

            var po = _fixture.Build<PriceOption>().With( p => p.StripePlanId, Guid.NewGuid().ToString() )
                                                            .With( p => p.AdditionalGuardianPlan, _fixture.Build<AddOnPriceOption>().With( p => p.StripePlanId, Guid.NewGuid().ToString() ).Create() )
                                                            .With( p => p.AdditionalWarriorPlan, _fixture.Build<AddOnPriceOption>().With( p => p.StripePlanId, Guid.NewGuid().ToString() ).Create() ).Create();
            mockPriceOptionManager.Setup( m => m.GetPriceOption( It.Is<Guid>( g => g.ToString() == request.BasePlanId ), It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( po ) );

            var existingBa = _fixture.Build<BillingAgreement>().With( b => b.Cancelled, DateTime.UtcNow ).Create();
            var existingUs = _fixture.Build<UserSubscription>().With( s => s.UserId, USER_ID ).With( s => s.BillingAgreementId, existingBa.Id ).With( s => s.Revised, (DateTime?)null ).Create();
            mockSubscriptionRepo.Setup( m => m.BillingAgreementsWithPlans ).Returns( CreateAsyncQueryable( new[] { existingBa } ) );
            var associatedSubscriptions = _fixture.Build<UserSubscription>().With( s => s.BillingAgreementId, existingBa.Id ).With( s => s.Revised, (DateTime?)null ).CreateMany( 8 ).ToArray();
            associatedSubscriptions[ 0 ] = existingUs;
            mockSubscriptionRepo.Setup( m => m.UserSubscriptions ).Returns( CreateAsyncQueryable( associatedSubscriptions ) );
            mockSubscriptionRepo.Setup( m => m.Users ).Returns( CreateAsyncQueryable( associatedSubscriptions.Select( s => new ApplicationUser { Id = s.UserId.ToString() } ) ) );
            mockDateTimeProvider.Setup( m => m.GetCurrentDateTime() ).Returns( DateTime.UtcNow );

            var pricePlanListDefinition = new Dictionary<string, int>();
            mockDatabaseObjectMapper.Setup( m => m.BuildPlanList( po.StripePlanId,
                                                                    po.AdditionalGuardianPlan.StripePlanId,
                                                                    po.AdditionalWarriorPlan.StripePlanId,
                                                                    request.NumberOfAdditionalGuardians,
                                                                    request.NumberOfAdditionalWarriors ) ).Returns( pricePlanListDefinition );
            mockStripeSubscriptionProvider.Setup( m => m.Create( user, request.StripePaymentToken, pricePlanListDefinition, It.IsAny<CancellationToken>(), po.SetupFee ) ).Returns( Task.FromResult( subscriptionId ) );

            var ba = _fixture.Build<BillingAgreement>().Create();
            mockDatabaseObjectMapper.Setup( m => m.CreateBillingAgreement( po.Frequency, po, request.NumberOfAdditionalGuardians, request.NumberOfAdditionalWarriors, PaymentMethod.Stripe, subscriptionId ) ).Returns( ba );
            var newSubscriptions = _fixture.Build<UserSubscription>().CreateMany( 5 ).ToArray();
            newSubscriptions.Skip( 2 ).First().UserId = USER_ID;
            mockDatabaseObjectMapper.Setup( m => m.UpdateBillingAgreementId( ba.Id, It.IsAny<IEnumerable<UserSubscription>>() ) ).Returns( newSubscriptions );
            mockSubscriptionRepo.Setup( m => m.Add( ba ) );
            mockSubscriptionRepo.Setup( m => m.AddRange( newSubscriptions ) );
            mockUnitOfWork.Setup( m => m.SaveChangesAsync( It.IsAny<CancellationToken>() ) ).ReturnsAsync( 1 );

            var result = await unitUnderTest.CreateSubscription( request, user, It.IsAny<CancellationToken>() );

            mockStripeSubscriptionProvider.Verify( m => m.Unsubscribe( It.IsAny<String>(), It.IsAny<CancellationToken>() ), Times.Never() );
            Assert.AreSame( ba, result.BillingAgreement );
            Assert.AreSame( newSubscriptions.Skip( 2 ).First(), result.UserSubscription );
        }

        [Test]
        public async Task CreateSubscription_Given_the_user_has_no_past_subscription()
        {
            var unitUnderTest = CreateManager();
            var request = _fixture.Build<BillingViewModel>().With( p => p.BasePlanId, Guid.NewGuid().ToString() ).Create();
            String userId = USER_ID.ToString();
            var childUsers = _fixture.Build<ApplicationUser>().With( u => u.ChildUsers, (List<ApplicationUser>)null ).CreateMany( 5 ).ToArray();
            foreach ( var cu in childUsers )
            {
                cu.Id = Guid.NewGuid().ToString();
            }
            var user = _fixture.Build<ApplicationUser>().With( u => u.Id, userId ).With( u => u.ChildUsers, childUsers ).Create();
            var subscriptionId = "asdfasfssadfsdf";

            var po = _fixture.Build<PriceOption>().With( p => p.StripePlanId, Guid.NewGuid().ToString() )
                                                            .With( p => p.AdditionalGuardianPlan, _fixture.Build<AddOnPriceOption>().With( p => p.StripePlanId, Guid.NewGuid().ToString() ).Create() )
                                                            .With( p => p.AdditionalWarriorPlan, _fixture.Build<AddOnPriceOption>().With( p => p.StripePlanId, Guid.NewGuid().ToString() ).Create() ).Create();
            mockPriceOptionManager.Setup( m => m.GetPriceOption( It.Is<Guid>( g => g.ToString() == request.BasePlanId ), It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( po ) );
            mockSubscriptionRepo.Setup( m => m.BillingAgreementsWithPlans ).Returns( CreateAsyncQueryable( Array.Empty<BillingAgreement>() ) );
            mockSubscriptionRepo.Setup( m => m.UserSubscriptions ).Returns( CreateAsyncQueryable( Array.Empty<UserSubscription>() ) );

            var pricePlanListDefinition = new Dictionary<string, int>();
            mockDatabaseObjectMapper.Setup( m => m.BuildPlanList( po.StripePlanId,
                                                                    po.AdditionalGuardianPlan.StripePlanId,
                                                                    po.AdditionalWarriorPlan.StripePlanId,
                                                                    request.NumberOfAdditionalGuardians,
                                                                    request.NumberOfAdditionalWarriors ) ).Returns( pricePlanListDefinition );
            mockStripeSubscriptionProvider.Setup( m => m.Create( user, request.StripePaymentToken, pricePlanListDefinition, It.IsAny<CancellationToken>(), po.SetupFee ) ).Returns( Task.FromResult( subscriptionId ) );

            var ba = _fixture.Build<BillingAgreement>().Create();
            mockDatabaseObjectMapper.Setup( m => m.CreateBillingAgreement( po.Frequency, po, request.NumberOfAdditionalGuardians, request.NumberOfAdditionalWarriors, PaymentMethod.Stripe, subscriptionId ) ).Returns( ba );

            var myNewSub = _fixture.Build<UserSubscription>().With( us => us.UserId, USER_ID ).Create();
            mockDatabaseObjectMapper.Setup( m => m.CreateUserSubscription( USER_ID.ToString(), ba.Id, true, UserRole.Guardian ) ).Returns( myNewSub );
            var expectedSubs = new List<UserSubscription>()
            {
                myNewSub
            };
            foreach ( var u in childUsers )
            {
                var uSub = _fixture.Build<UserSubscription>().With( us => us.UserId, new Guid( u.Id ) ).Create();
                mockDatabaseObjectMapper.Setup( m => m.CreateUserSubscription( u.Id, ba.Id, false, UserRole.Warrior ) ).Returns( uSub );
                expectedSubs.Add( uSub );
            }
            mockSubscriptionRepo.Setup( m => m.Add( ba ) );
            mockSubscriptionRepo.Setup( m => m.AddRange( It.Is<IEnumerable<UserSubscription>>( us => us.SequenceEqual( expectedSubs ) ) ) );
            mockUnitOfWork.Setup( m => m.SaveChangesAsync( It.IsAny<CancellationToken>() ) ).ReturnsAsync( 1 );

            var result = await unitUnderTest.CreateSubscription( request, user, It.IsAny<CancellationToken>() );

            mockStripeSubscriptionProvider.Verify( m => m.Unsubscribe( It.IsAny<String>(), It.IsAny<CancellationToken>() ), Times.Never() );
            Assert.AreSame( ba, result.BillingAgreement );
            Assert.AreSame( myNewSub, result.UserSubscription );
        }
    }
}
