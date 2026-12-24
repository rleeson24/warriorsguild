using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Areas.Guardian;
using WarriorsGuild.Areas.Payments;
using WarriorsGuild.Crosses;
using WarriorsGuild.Crosses.Crosses.Status;
using WarriorsGuild.Crosses.Mappers;
using WarriorsGuild.Crosses.Models;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Data.Models.Crosses;
using WarriorsGuild.Data.Models.Payments;
using WarriorsGuild.Data.Models.Rings;
using WarriorsGuild.Helpers.Utilities;
using WarriorsGuild.Models.Payments;
using WarriorsGuild.Providers;
using WarriorsGuild.Ranks;
using WarriorsGuild.Ranks.ViewModels;
using WarriorsGuild.Rings;
using static WarriorsGuild.Tests.TestHelpers;
using CrossPendingApprovalDetail = WarriorsGuild.Crosses.Crosses.Status.PendingApprovalDetail;
using RankPendingApprovalDetail = WarriorsGuild.Ranks.ViewModels.PendingApprovalDetail;
using RingPendingApprovalDetail = WarriorsGuild.Rings.Models.Status.PendingApprovalDetail;

namespace WarriorsGuild.Tests.Processes
{
    [TestFixture]
    public class GuardianDashboardTests
    {
        private MockRepository mockRepository;
        private Mock<IUserProvider> mockUserProvider;
        private Mock<IQueryableUserStore<ApplicationUser>> mockUserStore;
        private WarriorRoleUserManager userManager;
        private Mock<ISubscriptionManager> mockSubscriptionManager;
        private Mock<IRanksProvider> mockRanksProvider;
        private Mock<IRankApprovalsProvider> mockRankApprovalsProvider;
        private Mock<IRingsProvider> mockRingsProvider;
        private Mock<ICrossProvider> mockCrossProvider;
        private Mock<ICrossMapper> mockCrossMapper;
        private Mock<IDateTimeProvider> mockDateTimeProvider;
        private Mock<IServiceScopeFactory> mockScopeFactory;
        private Mock<IServiceScope> mockScope;
        private Mock<IServiceProvider> mockServiceProvider;
        private readonly Guid guardianId = Guid.NewGuid();
        private readonly Guid warriorId = Guid.NewGuid();
        private readonly Guid otherChildId = Guid.NewGuid();

        [SetUp]
        public void SetUp()
        {
            this.mockRepository = new MockRepository( MockBehavior.Strict );
            this.mockUserProvider = this.mockRepository.Create<IUserProvider>();
            this.mockUserStore = this.mockRepository.Create<IQueryableUserStore<ApplicationUser>>();
            this.userManager = new WarriorRoleUserManager( mockUserStore.Object );
            this.mockSubscriptionManager = this.mockRepository.Create<ISubscriptionManager>();
            this.mockRanksProvider = this.mockRepository.Create<IRanksProvider>();
            this.mockRankApprovalsProvider = this.mockRepository.Create<IRankApprovalsProvider>();
            this.mockRingsProvider = this.mockRepository.Create<IRingsProvider>();
            this.mockCrossProvider = this.mockRepository.Create<ICrossProvider>();
            this.mockCrossMapper = this.mockRepository.Create<ICrossMapper>();
            this.mockDateTimeProvider = this.mockRepository.Create<IDateTimeProvider>();
            this.mockScopeFactory = this.mockRepository.Create<IServiceScopeFactory>();
            this.mockScope = this.mockRepository.Create<IServiceScope>();
            this.mockServiceProvider = this.mockRepository.Create<IServiceProvider>();
            mockScopeFactory.Setup( m => m.CreateScope() ).Returns( mockScope.Object );
            mockScope.Setup( m => m.ServiceProvider ).Returns( mockServiceProvider.Object );
            mockScope.Setup( m => m.Dispose() );
            mockServiceProvider.Setup( m => m.GetService( It.IsAny<Type>() ) ).Returns( ( Type serviceType ) =>
            {
                if ( serviceType == typeof( IUserProvider ) ) return mockUserProvider.Object;
                if ( serviceType == typeof( ISubscriptionManager ) ) return mockSubscriptionManager.Object;
                if ( serviceType == typeof( IRanksProvider ) ) return mockRanksProvider.Object;
                if ( serviceType == typeof( IRankApprovalsProvider ) ) return mockRankApprovalsProvider.Object;
                if ( serviceType == typeof( IRingsProvider ) ) return mockRingsProvider.Object;
                if ( serviceType == typeof( ICrossProvider ) ) return mockCrossProvider.Object;
                if ( serviceType == typeof( UserManager<ApplicationUser> ) ) return userManager;
                return null;
            } );
        }

        [TearDown]
        public void TearDown()
        {
            this.mockRepository.VerifyAll();
        }

        private GuardianDashboard CreateDashboard()
        {
            return new GuardianDashboard(
                mockScopeFactory.Object,
                mockCrossMapper.Object,
                mockDateTimeProvider.Object );
        }

        [Test]
        public async Task GetDashboardAsync_ReturnsGuardianSummaryPlatinumRingsPinsAndChildWarriorProgress()
        {
            var dashboard = this.CreateDashboard();
            var guardian = new ApplicationUser { Id = guardianId.ToString(), FirstName = "Grace", LastName = "Hopper", UserName = "grace" };
            var warrior = new ApplicationUser { Id = warriorId.ToString(), FirstName = "Ada", LastName = "Lovelace", UserName = "ada" };
            var otherChild = new ApplicationUser { Id = otherChildId.ToString(), FirstName = "Not", LastName = "Warrior", UserName = "other" };
            userManager.WarriorIds.Add( warrior.Id );
            var platinum = new Ring { Id = Guid.NewGuid(), Name = "Courage", Type = RingType.Platinum };
            var silver = new Ring { Id = Guid.NewGuid(), Name = "Honor", Type = RingType.Silver };
            var guardianPin = new PinnedRing { UserId = guardianId, RingId = platinum.Id, Ring = platinum, PercentComplete = 40 };
            var warriorPin = new PinnedRing { UserId = warriorId, RingId = silver.Id, Ring = silver, PercentComplete = 20 };
            var warriorCross = new Cross { Id = Guid.NewGuid(), Name = "Faith" };
            var warriorPinnedCross = new PinnedCross { UserId = warriorId, CrossId = warriorCross.Id, Cross = warriorCross, PercentComplete = 50 };
            var completedCross = new Cross { Id = Guid.NewGuid(), Name = "Hope" };
            var completedCrossVm = new CrossViewModel { Id = completedCross.Id, Name = completedCross.Name };
            var rank = new MyRankViewModel { WorkingCompletionPercentage = 33 };
            var pendingRank = new RankPendingApprovalDetail();
            var pendingRing = new RingPendingApprovalDetail { RingId = silver.Id, RingName = silver.Name };
            var pendingCross = new CrossPendingApprovalDetail();
            var due = new DateTime( 2027, 1, 15 );

            mockUserProvider.Setup( m => m.GetUserWithAvatarAsync( guardianId.ToString(), It.IsAny<CancellationToken>() ) ).ReturnsAsync( guardian );
            mockSubscriptionManager.Setup( m => m.GetMySubscriptionAsync( guardianId.ToString(), It.IsAny<CancellationToken>() ) ).ReturnsAsync( new MySubscription
            {
                BillingAgreement = new BillingAgreement
                {
                    NextPaymentDue = due,
                    PriceOption = new PriceOption { Description = "Family" }
                }
            } );
            mockRingsProvider.Setup( m => m.GetCompletedAsync( guardianId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( new[] { platinum, silver } );
            mockRingsProvider.Setup( m => m.GetActivePinnedRings( guardianId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( new[] { guardianPin } );
            mockUserProvider.Setup( m => m.GetChildUsers( guardianId.ToString(), It.IsAny<CancellationToken>() ) ).ReturnsAsync( new[] { warrior, otherChild } );
            mockUserProvider.Setup( m => m.GetUserWithAvatarAsync( warrior.Id, It.IsAny<CancellationToken>() ) ).ReturnsAsync( warrior );
            mockRanksProvider.Setup( m => m.GetCurrentRankAsync( warriorId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( rank );
            mockRingsProvider.Setup( m => m.GetActivePinnedRings( warriorId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( new[] { warriorPin } );
            mockCrossProvider.Setup( m => m.GetActivePinnedCrosses( warriorId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( new[] { warriorPinnedCross } );
            mockRingsProvider.Setup( m => m.GetCompletedAsync( warriorId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( new[] { silver } );
            mockCrossProvider.Setup( m => m.GetCompletedAsync( warriorId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( new[] { completedCross } );
            mockCrossMapper.Setup( m => m.MapToViewModel( completedCross ) ).Returns( completedCrossVm );
            mockRankApprovalsProvider.Setup( m => m.GetPendingApprovalsAsync( warriorId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( new[] { pendingRank } );
            mockRingsProvider.Setup( m => m.GetPendingApprovalsAsync( warriorId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( new[] { pendingRing } );
            mockCrossProvider.Setup( m => m.GetPendingApprovalsAsync( warriorId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( new[] { pendingCross } );

            var result = await dashboard.GetDashboardAsync( guardianId, CancellationToken.None );

            Assert.AreEqual( guardian.Id, result.Guardian.Id );
            Assert.AreEqual( "Grace Hopper", result.Guardian.Name );
            Assert.AreEqual( "Family", result.Guardian.SubscriptionDescription );
            Assert.AreEqual( due, result.Guardian.SubscriptionExpires );
            Assert.AreEqual( 1, result.CompletedPlatinumRings.Count() );
            Assert.AreEqual( platinum.Id, result.CompletedPlatinumRings.Single().Id );
            Assert.AreEqual( guardianPin.RingId, result.PinnedRings.Single().RingId );
            Assert.AreEqual( 1, result.Warriors.Count() );
            var loaded = result.Warriors.Single();
            Assert.AreEqual( warrior.Id, loaded.Id );
            Assert.AreEqual( "Ada Lovelace", loaded.Name );
            Assert.AreSame( rank, loaded.Rank );
            Assert.AreEqual( warriorPin.RingId, loaded.PinnedRings.Single().RingId );
            Assert.AreEqual( warriorPinnedCross.CrossId, loaded.PinnedCrosses.Single().CrossId );
            Assert.AreEqual( silver.Id, loaded.CompletedRings.Single().Id );
            Assert.AreEqual( completedCrossVm.Id, loaded.CompletedCrosses.Single().Id );
            Assert.AreSame( pendingRank, loaded.PendingRankApproval );
            Assert.AreSame( pendingRing, loaded.PendingRingApprovals.Single() );
            Assert.AreSame( pendingCross, loaded.PendingCrossApprovals.Single() );
            mockRanksProvider.Verify( m => m.GetCurrentRankAsync( otherChildId, It.IsAny<CancellationToken>() ), Times.Never() );
        }

        [Test]
        public async Task GetDashboardAsync_WhenSubscriptionIsMissing_UsesCurrentTimeForExpiration()
        {
            var dashboard = this.CreateDashboard();
            var guardian = new ApplicationUser { Id = guardianId.ToString(), FirstName = "Grace", LastName = "Hopper", UserName = "grace" };
            var now = new DateTime( 2026, 12, 23 );
            mockUserProvider.Setup( m => m.GetUserWithAvatarAsync( guardianId.ToString(), It.IsAny<CancellationToken>() ) ).ReturnsAsync( guardian );
            mockSubscriptionManager.Setup( m => m.GetMySubscriptionAsync( guardianId.ToString(), It.IsAny<CancellationToken>() ) ).ReturnsAsync( (MySubscription)null );
            mockDateTimeProvider.Setup( m => m.GetCurrentDateTime() ).Returns( now );
            mockRingsProvider.Setup( m => m.GetCompletedAsync( guardianId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( Array.Empty<Ring>() );
            mockRingsProvider.Setup( m => m.GetActivePinnedRings( guardianId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( Array.Empty<PinnedRing>() );
            mockUserProvider.Setup( m => m.GetChildUsers( guardianId.ToString(), It.IsAny<CancellationToken>() ) ).ReturnsAsync( Array.Empty<ApplicationUser>() );

            var result = await dashboard.GetDashboardAsync( guardianId, CancellationToken.None );

            Assert.AreEqual( now, result.Guardian.SubscriptionExpires );
            Assert.IsEmpty( result.Warriors );
        }

        private class WarriorRoleUserManager : FakeUserManager
        {
            public HashSet<string> WarriorIds { get; } = new HashSet<string>();

            public WarriorRoleUserManager( IQueryableUserStore<ApplicationUser> userStore )
                : base( userStore )
            {
            }

            public override Task<bool> IsInRoleAsync( ApplicationUser user, string role )
            {
                return Task.FromResult( role == "Warrior" && WarriorIds.Contains( user.Id ) );
            }
        }
    }
}
