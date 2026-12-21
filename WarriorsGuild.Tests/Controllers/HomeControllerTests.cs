using IdentityServer4.Services;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using System;
using System.Threading.Tasks;
using WarriorsGuild.Controllers;
using WarriorsGuild.Helpers.Handlers.Errors;
using WarriorsGuild.Models;
using System.Threading;

namespace WarriorsGuild.Tests.Controllers
{
    [TestFixture]
    public class HomeControllerTests
    {
        private MockRepository mockRepository;
        private Mock<IExceptionNotifier> mockExceptionNotifier;
        private Mock<IConfiguration> mockConfiguration;
        private Mock<IIdentityServerInteractionService> mockInteraction;
        private Mock<IWebHostEnvironment> mockEnvironment;
        private Mock<ILogger<HomeController>> mockLogger;

        [SetUp]
        public void SetUp()
        {
            this.mockRepository = new MockRepository( MockBehavior.Strict );
            this.mockExceptionNotifier = this.mockRepository.Create<IExceptionNotifier>();
            this.mockConfiguration = this.mockRepository.Create<IConfiguration>();
            this.mockInteraction = this.mockRepository.Create<IIdentityServerInteractionService>();
            this.mockEnvironment = this.mockRepository.Create<IWebHostEnvironment>();
            this.mockLogger = new Mock<ILogger<HomeController>>( MockBehavior.Loose );
        }

        [TearDown]
        public void TearDown()
        {
            this.mockRepository.VerifyAll();
        }

        private HomeController CreateHomeController( Exception originalException )
        {
            var controller = new HomeController(
                this.mockExceptionNotifier.Object,
                this.mockConfiguration.Object,
                this.mockInteraction.Object,
                this.mockEnvironment.Object,
                this.mockLogger.Object,
                this.mockInteraction.Object );

            var httpContext = new DefaultHttpContext();
            httpContext.Features.Set<IExceptionHandlerPathFeature>( new ExceptionHandlerFeature
            {
                Error = originalException,
                Path = "/Manage/Subscription"
            } );
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = httpContext
            };
            return controller;
        }

        [Test]
        public async Task Error_UnhandledException_ReturnsErrorViewAndNotifies()
        {
            var originalException = new InvalidOperationException( "Stripe update failed" );
            var unitUnderTest = CreateHomeController( originalException );
            mockExceptionNotifier.Setup( n => n.NotifyAsync( unitUnderTest.HttpContext, originalException, "/Manage/Subscription", "rleeson_2000@yahoo.com", It.IsAny<string>(), It.IsAny<CancellationToken>() ) )
                .Returns( Task.CompletedTask );

            var result = await unitUnderTest.Error( null );

            var viewResult = result as ViewResult;
            Assert.That( viewResult, Is.Not.Null );
            var model = viewResult.Model as ErrorViewModel;
            Assert.That( model, Is.Not.Null );
            Assert.That( model.Error, Does.Contain( "Stripe update failed" ) );
        }
    }
}
