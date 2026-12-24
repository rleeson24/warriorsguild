using Microsoft.Extensions.DependencyInjection;
using Moq;
using NUnit.Framework;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Areas.Profile;
using WarriorsGuild.Crosses;
using WarriorsGuild.Crosses.Mappers;
using WarriorsGuild.Crosses.Models;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Data.Models.Crosses;
using WarriorsGuild.Data.Models.Rings;
using WarriorsGuild.Providers;
using WarriorsGuild.Ranks;
using WarriorsGuild.Ranks.ViewModels;
using WarriorsGuild.Rings;

namespace WarriorsGuild.Tests.Processes
{
    [TestFixture]
    public class ProfileProgressTests
    {
        private MockRepository mockRepository;
        private Mock<IUserProvider> mockUserProvider;
        private Mock<IRanksProvider> mockRanksProvider;
        private Mock<IRankRequirementProvider> mockRankRequirementProvider;
        private Mock<IRingsProvider> mockRingsProvider;
        private Mock<ICrossProvider> mockCrossProvider;
        private Mock<ICrossMapper> mockCrossMapper;
        private Mock<IServiceScopeFactory> mockScopeFactory;
        private Mock<IServiceScope> mockScope;
        private Mock<IServiceProvider> mockServiceProvider;
        private readonly Guid viewedUserId = Guid.NewGuid();

        [SetUp]
        public void SetUp()
        {
            this.mockRepository = new MockRepository( MockBehavior.Strict );
            this.mockUserProvider = this.mockRepository.Create<IUserProvider>();
            this.mockRanksProvider = this.mockRepository.Create<IRanksProvider>();
            this.mockRankRequirementProvider = this.mockRepository.Create<IRankRequirementProvider>();
            this.mockRingsProvider = this.mockRepository.Create<IRingsProvider>();
            this.mockCrossProvider = this.mockRepository.Create<ICrossProvider>();
            this.mockCrossMapper = this.mockRepository.Create<ICrossMapper>();
            this.mockScopeFactory = this.mockRepository.Create<IServiceScopeFactory>();
            this.mockScope = this.mockRepository.Create<IServiceScope>();
            this.mockServiceProvider = this.mockRepository.Create<IServiceProvider>();
            mockScopeFactory.Setup( m => m.CreateScope() ).Returns( mockScope.Object );
            mockScope.Setup( m => m.ServiceProvider ).Returns( mockServiceProvider.Object );
            mockScope.Setup( m => m.Dispose() );
            mockServiceProvider.Setup( m => m.GetService( It.IsAny<Type>() ) ).Returns( ( Type serviceType ) =>
            {
                if ( serviceType == typeof( IUserProvider ) ) return mockUserProvider.Object;
                if ( serviceType == typeof( IRanksProvider ) ) return mockRanksProvider.Object;
                if ( serviceType == typeof( IRankRequirementProvider ) ) return mockRankRequirementProvider.Object;
                if ( serviceType == typeof( IRingsProvider ) ) return mockRingsProvider.Object;
                if ( serviceType == typeof( ICrossProvider ) ) return mockCrossProvider.Object;
                return null;
            } );
        }

        [TearDown]
        public void TearDown()
        {
            this.mockRepository.VerifyAll();
        }

        private ProfileProgress CreateProgress()
        {
            return new ProfileProgress( mockScopeFactory.Object, mockCrossMapper.Object );
        }

        [Test]
        public async Task GetProgressAsync_WhenViewedUserIsMissing_ReturnsNull()
        {
            var progress = this.CreateProgress();
            mockUserProvider.Setup( m => m.FindUserAsync( viewedUserId.ToString(), It.IsAny<CancellationToken>() ) ).ReturnsAsync( (ApplicationUser)null );

            var result = await progress.GetProgressAsync( viewedUserId, CancellationToken.None );

            Assert.IsNull( result );
        }

        [Test]
        public async Task GetProgressAsync_ReturnsViewedWarriorRankRequirementsPinsAndCompletedGoals()
        {
            var progress = this.CreateProgress();
            var viewedUser = new ApplicationUser { Id = viewedUserId.ToString(), FirstName = "Ada", LastName = "Lovelace" };
            var workingRank = new RankViewModel { Id = Guid.NewGuid(), Name = "Squire" };
            var rank = new MyRankViewModel { WorkingRank = workingRank, WorkingCompletionPercentage = 40 };
            var requirement = new RankRequirementViewModel();
            var ring = new Ring { Id = Guid.NewGuid(), Name = "Honor" };
            var pinnedRing = new PinnedRing { UserId = viewedUserId, RingId = ring.Id, Ring = ring, PercentComplete = 25 };
            var cross = new Cross { Id = Guid.NewGuid(), Name = "Faith" };
            var pinnedCross = new PinnedCross { UserId = viewedUserId, CrossId = cross.Id, Cross = cross, PercentComplete = 50 };
            var completedRing = new Ring { Id = Guid.NewGuid(), Name = "Courage" };
            var completedCross = new Cross { Id = Guid.NewGuid(), Name = "Hope" };
            var completedCrossVm = new CrossViewModel { Id = completedCross.Id, Name = completedCross.Name };

            mockUserProvider.Setup( m => m.FindUserAsync( viewedUserId.ToString(), It.IsAny<CancellationToken>() ) ).ReturnsAsync( viewedUser );
            mockRanksProvider.Setup( m => m.GetCurrentRankAsync( viewedUserId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( rank );
            mockRankRequirementProvider.Setup( m => m.GetRequirementsWithStatus( workingRank.Id, viewedUserId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( new[] { requirement } );
            mockRingsProvider.Setup( m => m.GetActivePinnedRings( viewedUserId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( new[] { pinnedRing } );
            mockCrossProvider.Setup( m => m.GetActivePinnedCrosses( viewedUserId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( new[] { pinnedCross } );
            mockRingsProvider.Setup( m => m.GetCompletedAsync( viewedUserId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( new[] { completedRing } );
            mockCrossProvider.Setup( m => m.GetCompletedAsync( viewedUserId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( new[] { completedCross } );
            mockCrossMapper.Setup( m => m.MapToViewModel( completedCross ) ).Returns( completedCrossVm );

            var result = await progress.GetProgressAsync( viewedUserId, CancellationToken.None );

            Assert.AreSame( rank, result.Rank );
            Assert.AreSame( requirement, result.Requirements.Single() );
            Assert.AreEqual( pinnedRing.RingId, result.PinnedRings.Single().RingId );
            Assert.AreEqual( pinnedCross.CrossId, result.PinnedCrosses.Single().CrossId );
            Assert.AreEqual( completedRing.Id, result.CompletedRings.Single().Id );
            Assert.AreEqual( completedCrossVm.Id, result.CompletedCrosses.Single().Id );
        }
    }
}
