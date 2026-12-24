using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;
using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Areas.Guardian;
using WarriorsGuild.Areas.Guardian.Controllers;
using WarriorsGuild.Areas.Payments;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Models.Guardian;
using WarriorsGuild.Providers;
using static WarriorsGuild.Tests.TestHelpers;

namespace WarriorsGuild.Tests.Areas.Guardian.Controllers
{
    [TestFixture]
    public class GuardianControllerTests
    {
        private MockRepository mockRepository;
        private Mock<IUserProvider> mockUserProvider;
        private Mock<IQueryableUserStore<ApplicationUser>> mockUserStore;
        private FakeUserManager userManager;
        private Mock<ISubscriptionManager> mockSubscriptionManager;
        private Mock<IGuardianIntroProvider> mockGuardianIntroProvider;
        private Mock<IGuardianDashboard> mockGuardianDashboard;
        private readonly Guid guardianId = Guid.NewGuid();

        [SetUp]
        public void SetUp()
        {
            this.mockRepository = new MockRepository( MockBehavior.Strict );
            this.mockUserProvider = this.mockRepository.Create<IUserProvider>();
            this.mockUserStore = this.mockRepository.Create<IQueryableUserStore<ApplicationUser>>();
            this.userManager = new FakeUserManager( mockUserStore.Object );
            this.mockSubscriptionManager = this.mockRepository.Create<ISubscriptionManager>();
            this.mockGuardianIntroProvider = this.mockRepository.Create<IGuardianIntroProvider>();
            this.mockGuardianDashboard = this.mockRepository.Create<IGuardianDashboard>();
        }

        [TearDown]
        public void TearDown()
        {
            this.mockRepository.VerifyAll();
        }

        private GuardianController CreateController()
        {
            var controller = new GuardianController(
                Mock.Of<IHttpContextAccessor>(),
                userManager,
                mockUserProvider.Object,
                mockSubscriptionManager.Object,
                mockGuardianIntroProvider.Object,
                mockGuardianDashboard.Object );
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal( new ClaimsIdentity( new[] { new Claim( "sub", guardianId.ToString() ) }, "TestAuthentication" ) )
                }
            };
            return controller;
        }

        [Test]
        public async Task GetDashboard_ReturnsTheDashboardForTheSignedInGuardian()
        {
            var controller = this.CreateController();
            var expected = new GuardianDashboardViewModel();
            mockUserProvider.Setup( m => m.GetMyUserId( It.IsAny<System.Security.Claims.ClaimsPrincipal>() ) ).Returns( guardianId );
            mockGuardianDashboard.Setup( m => m.GetDashboardAsync( guardianId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( expected );

            var result = await controller.GetDashboard( CancellationToken.None );
            var contentResult = result.Result as OkObjectResult;

            Assert.IsInstanceOf<OkObjectResult>( contentResult );
            Assert.AreSame( expected, contentResult.Value );
        }
    }
}
