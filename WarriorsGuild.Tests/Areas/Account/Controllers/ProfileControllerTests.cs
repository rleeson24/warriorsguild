using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Areas.Account;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Data.Models.Account;
using WarriorsGuild.DataAccess;
using WarriorsGuild.Email;
using WarriorsGuild.Helpers.Utilities;
using WarriorsGuild.Helpers.Utilities.Files;
using WarriorsGuild.Models;
using WarriorsGuild.Models.Account;
using WarriorsGuild.Providers;
using static WarriorsGuild.Tests.TestHelpers;

namespace WarriorsGuild.Tests.Areas.Account.Controllers
{
    [TestFixture]
    public class ProfileControllerTests
    {
        private MockRepository mockRepository;
        private Mock<IUserProvider> mockUserProvider;
        private Mock<IMultipartFormReader> mockMultipartReader;
        private Mock<IAccountRepository> mockAccountRepository;
        private Mock<IQueryableExecutor> mockQueries;
        private Mock<IUnitOfWork> mockUnitOfWork;
        private Mock<IHttpContextAccessor> mockHttpContextAccessor;
        private Mock<IWebHostEnvironment> mockEnvironment;
        private Mock<ILogger<ProfileController>> mockLogger;
        private Mock<IEmailSendHelper> mockEmailSendHelper;
        private Mock<IQueryableUserStore<ApplicationUser>> mockUserStore;
        private ProfileUserManager userManager;
        private IConfiguration configuration;
        private readonly Guid userId = Guid.NewGuid();

        [SetUp]
        public void SetUp()
        {
            this.mockRepository = new MockRepository( MockBehavior.Strict );
            this.mockUserProvider = this.mockRepository.Create<IUserProvider>();
            this.mockMultipartReader = this.mockRepository.Create<IMultipartFormReader>();
            this.mockAccountRepository = this.mockRepository.Create<IAccountRepository>();
            this.mockQueries = this.mockRepository.Create<IQueryableExecutor>();
            this.mockUnitOfWork = this.mockRepository.Create<IUnitOfWork>();
            this.mockHttpContextAccessor = this.mockRepository.Create<IHttpContextAccessor>();
            this.mockEnvironment = this.mockRepository.Create<IWebHostEnvironment>();
            this.mockLogger = this.mockRepository.Create<ILogger<ProfileController>>();
            this.mockEmailSendHelper = this.mockRepository.Create<IEmailSendHelper>();
            this.mockUserStore = this.mockRepository.Create<IQueryableUserStore<ApplicationUser>>();
            this.userManager = new ProfileUserManager( mockUserStore.Object );

            var session = new Mock<ISession>();
            var httpContext = new DefaultHttpContext { Session = session.Object };
            this.mockHttpContextAccessor.Setup( m => m.HttpContext ).Returns( httpContext );

            configuration = new ConfigurationBuilder()
                .AddInMemoryCollection( new Dictionary<string, string> { { "FileSizeLimit", "62515654" } } )
                .Build();
        }

        [TearDown]
        public void TearDown()
        {
            this.mockRepository.VerifyAll();
        }

        private ProfileController CreateController()
        {
            var sessionManager = new SessionManager( mockHttpContextAccessor.Object );
            var controller = new ProfileController(
                userManager,
                mockMultipartReader.Object,
                mockUserProvider.Object,
                mockAccountRepository.Object,
                mockQueries.Object,
                mockUnitOfWork.Object,
                mockHttpContextAccessor.Object,
                sessionManager,
                mockEnvironment.Object,
                configuration,
                mockLogger.Object,
                mockEmailSendHelper.Object );
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal( new ClaimsIdentity( new[] { new Claim( "sub", userId.ToString() ) }, "TestAuthentication" ) )
                }
            };
            return controller;
        }

        private EditProfileViewModel CreateModel( string email, string emailConfirmed )
        {
            return new EditProfileViewModel
            {
                User = new UserProfile
                {
                    Id = userId.ToString(),
                    Email = email,
                    EmailConfirmed = emailConfirmed,
                    FirstName = "Pat",
                    LastName = "Lee",
                    UserName = email
                }
            };
        }

        [Test]
        public async Task PostMe_Given_a_model_error_Returns_ValidationProblemDetails()
        {
            var controller = CreateController();
            controller.ModelState.AddModelError( "User.Email", "The Email field is required." );
            mockUserProvider.Setup( m => m.GetMyUserId( It.IsAny<ClaimsPrincipal>() ) ).Returns( userId );

            var result = await controller.PostMe( CreateModel( "pat@example.com", "pat@example.com" ), CancellationToken.None );
            var badRequest = result as BadRequestObjectResult;
            var problem = badRequest.Value as ValidationProblemDetails;

            Assert.IsInstanceOf<BadRequestObjectResult>( result );
            Assert.IsNotNull( problem );
            Assert.IsTrue( problem.Errors.ContainsKey( "User.Email" ) );
        }

        [Test]
        public async Task PostMe_Given_duplicate_email_Returns_UserEmail_error()
        {
            var controller = CreateController();
            var currentUser = new ApplicationUser { Id = userId.ToString(), Email = "old@example.com" };
            userManager.UserById = currentUser;
            userManager.UserByEmail = new ApplicationUser { Id = Guid.NewGuid().ToString(), Email = "taken@example.com" };
            mockUserProvider.Setup( m => m.GetMyUserId( It.IsAny<ClaimsPrincipal>() ) ).Returns( userId );

            var result = await controller.PostMe( CreateModel( "taken@example.com", "taken@example.com" ), CancellationToken.None );
            var badRequest = result as BadRequestObjectResult;
            var problem = badRequest.Value as ValidationProblemDetails;

            Assert.IsInstanceOf<BadRequestObjectResult>( result );
            Assert.IsNotNull( problem );
            Assert.IsTrue( problem.Errors.ContainsKey( "User.Email" ) );
            Assert.AreEqual( "An account already exists with email taken@example.com.", problem.Errors[ "User.Email" ][ 0 ] );
        }

        [Test]
        public async Task PostMe_Given_email_confirmation_mismatch_Returns_UserEmailConfirmed_error()
        {
            var controller = CreateController();
            userManager.UserById = new ApplicationUser { Id = userId.ToString(), Email = "old@example.com" };
            mockUserProvider.Setup( m => m.GetMyUserId( It.IsAny<ClaimsPrincipal>() ) ).Returns( userId );

            var result = await controller.PostMe( CreateModel( "new@example.com", "other@example.com" ), CancellationToken.None );
            var badRequest = result as BadRequestObjectResult;
            var problem = badRequest.Value as ValidationProblemDetails;

            Assert.IsInstanceOf<BadRequestObjectResult>( result );
            Assert.IsNotNull( problem );
            Assert.IsTrue( problem.Errors.ContainsKey( "User.EmailConfirmed" ) );
            Assert.AreEqual( "The Email Address and its confirmation must match", problem.Errors[ "User.EmailConfirmed" ][ 0 ] );
        }

        [Test]
        public async Task PostMe_Given_email_unchanged_and_confirmation_mismatch_Returns_UserEmailConfirmed_error()
        {
            var controller = CreateController();
            userManager.UserById = new ApplicationUser { Id = userId.ToString(), Email = "pat@example.com" };
            mockUserProvider.Setup( m => m.GetMyUserId( It.IsAny<ClaimsPrincipal>() ) ).Returns( userId );

            var result = await controller.PostMe( CreateModel( "pat@example.com", "pat@example" ), CancellationToken.None );
            var badRequest = result as BadRequestObjectResult;
            var problem = badRequest.Value as ValidationProblemDetails;

            Assert.IsInstanceOf<BadRequestObjectResult>( result );
            Assert.IsNotNull( problem );
            Assert.IsTrue( problem.Errors.ContainsKey( "User.EmailConfirmed" ) );
            Assert.AreEqual( "The Email Address and its confirmation must match", problem.Errors[ "User.EmailConfirmed" ][ 0 ] );
            Assert.AreEqual( 0, userManager.UpdateCount );
        }

        [Test]
        public async Task PostMe_Given_matching_email_Updates_profile_and_returns_success_message()
        {
            var controller = CreateController();
            userManager.UserById = new ApplicationUser { Id = userId.ToString(), Email = "pat@example.com", UserName = "pat@example.com" };
            mockUserProvider.Setup( m => m.GetMyUserId( It.IsAny<ClaimsPrincipal>() ) ).Returns( userId );

            var result = await controller.PostMe( CreateModel( "pat@example.com", "pat@example.com" ), CancellationToken.None );
            var ok = result as OkObjectResult;

            Assert.IsInstanceOf<OkObjectResult>( result );
            Assert.AreEqual( 1, userManager.UpdateCount );
            Assert.IsNull( userManager.LastSetEmail );
            Assert.AreEqual( "Your profile has been successfully updated", ok.Value.GetType().GetProperty( "message" ).GetValue( ok.Value ) );
        }

        [Test]
        public async Task PostMe_Given_matching_new_email_Sets_email_and_sends_confirmation()
        {
            var controller = CreateController();
            var urlHelper = this.mockRepository.Create<IUrlHelper>();
            urlHelper.Setup( m => m.Action( It.IsAny<Microsoft.AspNetCore.Mvc.Routing.UrlActionContext>() ) ).Returns( "https://localhost/Account/ConfirmEmail" );
            controller.Url = urlHelper.Object;
            controller.ControllerContext.HttpContext.Request.Scheme = "https";
            userManager.UserById = new ApplicationUser { Id = userId.ToString(), Email = "old@example.com", UserName = "old@example.com" };
            mockUserProvider.Setup( m => m.GetMyUserId( It.IsAny<ClaimsPrincipal>() ) ).Returns( userId );
            mockEmailSendHelper.Setup( m => m.TrySendAsync( "Confirmation email link", It.IsAny<string>(), "new@example.com", EmailView.Generic, "Failed to send profile email confirmation", CancellationToken.None ) ).ReturnsAsync( true );

            var result = await controller.PostMe( CreateModel( "new@example.com", "new@example.com" ), CancellationToken.None );
            var ok = result as OkObjectResult;

            Assert.IsInstanceOf<OkObjectResult>( result );
            Assert.AreEqual( "new@example.com", userManager.LastSetEmail );
            Assert.AreEqual( "Your profile has been successfully updated. Check the new email address for a confirmation link before your next sign-in.", ok.Value.GetType().GetProperty( "message" ).GetValue( ok.Value ) );
        }

        [Test]
        public async Task PostMe_Given_update_failure_Returns_ValidationProblemDetails()
        {
            var controller = CreateController();
            userManager.UserById = new ApplicationUser { Id = userId.ToString(), Email = "pat@example.com", UserName = "pat@example.com" };
            userManager.UpdateResult = IdentityResult.Failed( new IdentityError { Description = "The user name is already taken." } );
            mockUserProvider.Setup( m => m.GetMyUserId( It.IsAny<ClaimsPrincipal>() ) ).Returns( userId );

            var result = await controller.PostMe( CreateModel( "pat@example.com", "pat@example.com" ), CancellationToken.None );
            var badRequest = result as BadRequestObjectResult;
            var problem = badRequest.Value as ValidationProblemDetails;

            Assert.IsInstanceOf<BadRequestObjectResult>( result );
            Assert.IsNotNull( problem );
            Assert.AreEqual( "The user name is already taken.", problem.Errors[ "" ][ 0 ] );
        }

        private class ProfileUserManager : FakeUserManager
        {
            public ApplicationUser UserById { get; set; }
            public ApplicationUser UserByEmail { get; set; }
            public IdentityResult UpdateResult { get; set; } = IdentityResult.Success;
            public int UpdateCount { get; set; }
            public string LastSetEmail { get; set; }

            public ProfileUserManager( IQueryableUserStore<ApplicationUser> userStore )
                : base( userStore )
            {
            }

            public override Task<ApplicationUser> FindByIdAsync( string userId )
            {
                return Task.FromResult( UserById );
            }

            public override Task<ApplicationUser> FindByEmailAsync( string email )
            {
                return Task.FromResult( UserByEmail );
            }

            public override Task<IdentityResult> UpdateAsync( ApplicationUser user )
            {
                UpdateCount++;
                return Task.FromResult( UpdateResult );
            }

            public override Task<IdentityResult> SetEmailAsync( ApplicationUser user, string email )
            {
                LastSetEmail = email;
                user.Email = email;
                user.EmailConfirmed = false;
                return Task.FromResult( IdentityResult.Success );
            }

            public override Task<string> GenerateEmailConfirmationTokenAsync( ApplicationUser user )
            {
                return Task.FromResult( "confirm-code" );
            }
        }
    }
}
