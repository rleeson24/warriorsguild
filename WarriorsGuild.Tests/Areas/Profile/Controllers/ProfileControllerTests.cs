using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;
using System;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Areas.Profile;
using WarriorsGuild.Areas.Profile.Controllers;
using WarriorsGuild.Models;
using WarriorsGuild.Providers;

namespace WarriorsGuild.Tests.Areas.Profile.Controllers
{
    [TestFixture]
    public class ProfileControllerTests
    {
        private MockRepository mockRepository;
        private Mock<IUserProvider> mockUserProvider;
        private Mock<IProfileProgress> mockProfileProgress;
        private readonly Guid viewedUserId = Guid.NewGuid();

        [SetUp]
        public void SetUp()
        {
            this.mockRepository = new MockRepository( MockBehavior.Strict );
            this.mockUserProvider = this.mockRepository.Create<IUserProvider>();
            this.mockProfileProgress = this.mockRepository.Create<IProfileProgress>();
        }

        [TearDown]
        public void TearDown()
        {
            this.mockRepository.VerifyAll();
        }

        private ProfileController CreateController()
        {
            return new ProfileController( mockUserProvider.Object, mockProfileProgress.Object );
        }

        [Test]
        public async Task GetProgress_ReturnsTheViewedWarriorProgress()
        {
            var controller = this.CreateController();
            var expected = new ProfileProgressViewModel();
            mockProfileProgress.Setup( m => m.GetProgressAsync( viewedUserId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( expected );

            var result = await controller.GetProgress( viewedUserId, CancellationToken.None );
            var contentResult = result.Result as OkObjectResult;

            Assert.IsInstanceOf<OkObjectResult>( contentResult );
            Assert.AreSame( expected, contentResult.Value );
        }

        [Test]
        public async Task GetProgress_WhenViewedUserIsMissing_ReturnsNotFound()
        {
            var controller = this.CreateController();
            mockProfileProgress.Setup( m => m.GetProgressAsync( viewedUserId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( (ProfileProgressViewModel)null );

            var result = await controller.GetProgress( viewedUserId, CancellationToken.None );

            Assert.IsInstanceOf<NotFoundResult>( result.Result );
        }
    }
}
