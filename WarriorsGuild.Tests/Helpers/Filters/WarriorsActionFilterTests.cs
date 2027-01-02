using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Moq;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Crosses;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Helpers;
using WarriorsGuild.Helpers.Filters;
using WarriorsGuild.Helpers.Utilities;
using WarriorsGuild.Providers;
using WarriorsGuild.Ranks;
using WarriorsGuild.Rings;

namespace WarriorsGuild.Tests.Helpers.Filters
{
    [TestFixture]
    public class WarriorsActionFilterTests
    {
        private MockRepository mockRepository;
        private Mock<IValuesHolder> mockValuesHolder;
        private Mock<IRanksProvider> mockRanksProvider;
        private Mock<IRingsProvider> mockRingsProvider;
        private Mock<ICrossProvider> mockCrossProvider;
        private Mock<ICovenantProvider> mockCovenantProvider;
        private Mock<IGuardianIntroProvider> mockGuardianIntroProvider;
        private Mock<IUserProvider> mockUserProvider;
        private Mock<IRankApprovalsProvider> mockRankApprovalsProvider;
        private readonly Guid userId = Guid.NewGuid();

        [SetUp]
        public void SetUp()
        {
            this.mockRepository = new MockRepository( MockBehavior.Strict );
            this.mockValuesHolder = this.mockRepository.Create<IValuesHolder>();
            this.mockRanksProvider = this.mockRepository.Create<IRanksProvider>();
            this.mockRingsProvider = this.mockRepository.Create<IRingsProvider>();
            this.mockCrossProvider = this.mockRepository.Create<ICrossProvider>();
            this.mockCovenantProvider = this.mockRepository.Create<ICovenantProvider>();
            this.mockGuardianIntroProvider = this.mockRepository.Create<IGuardianIntroProvider>();
            this.mockUserProvider = this.mockRepository.Create<IUserProvider>();
            this.mockRankApprovalsProvider = this.mockRepository.Create<IRankApprovalsProvider>();
        }

        [TearDown]
        public void TearDown()
        {
            this.mockRepository.VerifyAll();
        }

        private WarriorsActionFilter CreateFilter( HttpContext httpContext )
        {
            var accessor = new Mock<IHttpContextAccessor>();
            accessor.Setup( a => a.HttpContext ).Returns( httpContext );
            return new WarriorsActionFilter(
                new SessionManager( accessor.Object ),
                this.mockValuesHolder.Object,
                this.mockRanksProvider.Object,
                this.mockRingsProvider.Object,
                this.mockCrossProvider.Object,
                this.mockCovenantProvider.Object,
                this.mockUserProvider.Object,
                this.mockGuardianIntroProvider.Object,
                this.mockRankApprovalsProvider.Object );
        }

        private ClaimsPrincipal CreateUser( params string[] roles )
        {
            var claims = new List<Claim>();
            foreach ( var role in roles )
            {
                claims.Add( new Claim( ClaimTypes.Role, role ) );
            }
            return new ClaimsPrincipal( new ClaimsIdentity( claims, "TestAuthentication" ) );
        }

        private ResultExecutingContext CreateContext( ClaimsPrincipal user, string actionName )
        {
            var httpContext = new DefaultHttpContext();
            httpContext.User = user;
            httpContext.Session = new Mock<ISession>().Object;
            var actionDescriptor = new ControllerActionDescriptor
            {
                ActionName = actionName
            };
            var actionContext = new ActionContext( httpContext, new RouteData(), actionDescriptor );
            var controller = new FilterTestController();
            controller.ControllerContext = new ControllerContext( actionContext );
            return new ResultExecutingContext( actionContext, new List<IFilterMetadata>(), new EmptyResult(), controller );
        }

        private void SetupGuardianLookups()
        {
            this.mockUserProvider.Setup( m => m.GetMyUserId( It.IsAny<ClaimsPrincipal>() ) ).Returns( this.userId );
            this.mockUserProvider.Setup( m => m.GetChildUsers( this.userId.ToString(), It.IsAny<CancellationToken>() ) )
                .ReturnsAsync( Array.Empty<ApplicationUser>() );
            this.mockRankApprovalsProvider.Setup( m => m.GetWarriorIdsWithPendingApprovalsAsync( It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>() ) )
                .ReturnsAsync( Array.Empty<Guid>() );
            this.mockRingsProvider.Setup( m => m.GetWarriorIdsWithPendingApprovalsAsync( It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>() ) )
                .ReturnsAsync( Array.Empty<Guid>() );
            this.mockCrossProvider.Setup( m => m.GetWarriorIdsWithPendingApprovalsAsync( It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>() ) )
                .ReturnsAsync( Array.Empty<Guid>() );
        }

        private async Task<bool> ExecuteAsync( WarriorsActionFilter filter, ResultExecutingContext context )
        {
            var nextCalled = false;
            await filter.OnResultExecutionAsync( context, () =>
            {
                nextCalled = true;
                return Task.FromResult( new ResultExecutedContext( context, context.Filters, context.Result, context.Controller ) );
            } );
            return nextCalled;
        }

        [Test]
        public async Task OnResultExecutionAsync_GuardianWithoutIntro_RedirectsToGuardianIntro()
        {
            var context = this.CreateContext( this.CreateUser( "Guardian" ), "Index" );
            var filter = this.CreateFilter( context.HttpContext );
            this.SetupGuardianLookups();
            this.mockGuardianIntroProvider.Setup( m => m.GuardianHasWatchedIntroVideo( this.userId, It.IsAny<CancellationToken>() ) )
                .ReturnsAsync( false );

            var nextCalled = await this.ExecuteAsync( filter, context );

            Assert.That( nextCalled, Is.True );
            Assert.That( context.HttpContext.Response.Headers[ "Location" ].ToString(), Is.EqualTo( "/Dashboard/GuardianIntro" ) );
        }

        [Test]
        public async Task OnResultExecutionAsync_AdminGuardianWithoutIntro_DoesNotRedirectToGuardianIntro()
        {
            var context = this.CreateContext( this.CreateUser( "Guardian", "Admin" ), "Index" );
            var filter = this.CreateFilter( context.HttpContext );
            this.SetupGuardianLookups();

            var nextCalled = await this.ExecuteAsync( filter, context );

            Assert.That( nextCalled, Is.True );
            Assert.That( context.HttpContext.Response.Headers.ContainsKey( "Location" ), Is.False );
        }

        [Test]
        public async Task OnResultExecutionAsync_GuardianWhoWatchedIntro_DoesNotRedirectToGuardianIntro()
        {
            var context = this.CreateContext( this.CreateUser( "Guardian" ), "Index" );
            var filter = this.CreateFilter( context.HttpContext );
            this.SetupGuardianLookups();
            this.mockGuardianIntroProvider.Setup( m => m.GuardianHasWatchedIntroVideo( this.userId, It.IsAny<CancellationToken>() ) )
                .ReturnsAsync( true );
            this.mockValuesHolder.SetupGet( m => m.HasActiveSubscription ).Returns( true );

            var nextCalled = await this.ExecuteAsync( filter, context );

            Assert.That( nextCalled, Is.True );
            Assert.That( context.HttpContext.Response.Headers.ContainsKey( "Location" ), Is.False );
        }

        private class FilterTestController : Controller
        {
        }
    }
}
