using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using WarriorsGuild.Email;
using WarriorsGuild.Helpers.Handlers.Errors;

namespace WarriorsGuild.Tests.Helpers.Handlers.Errors
{
    [TestFixture]
    public class HttpResponseExceptionFilterTests
    {
        private MockRepository mockRepository;
        private Mock<IEmailProvider> mockEmailProvider;
        private Mock<ILogger<HttpResponseExceptionFilter>> mockLogger;
        private Mock<IWebHostEnvironment> mockEnvironment;

        [SetUp]
        public void SetUp()
        {
            this.mockRepository = new MockRepository( MockBehavior.Strict );
            this.mockEmailProvider = this.mockRepository.Create<IEmailProvider>();
            this.mockLogger = new Mock<ILogger<HttpResponseExceptionFilter>>( MockBehavior.Loose );
            this.mockEnvironment = this.mockRepository.Create<IWebHostEnvironment>();
        }

        [TearDown]
        public void TearDown()
        {
            this.mockRepository.VerifyAll();
        }

        private HttpResponseExceptionFilter CreateFilter()
        {
            return new HttpResponseExceptionFilter( this.mockEmailProvider.Object, this.mockLogger.Object, this.mockEnvironment.Object );
        }

        private static ExceptionContext CreateExceptionContext( Exception exception )
        {
            var httpContext = new DefaultHttpContext();
            httpContext.Request.Path = "/api/PriceOptions/1/Activate";
            httpContext.Request.Headers[ "Authorization" ] = "Bearer secret-token";
            httpContext.Request.Headers[ "Cookie" ] = "session=secret";
            var actionContext = new ActionContext( httpContext, new RouteData(), new ActionDescriptor() );
            return new ExceptionContext( actionContext, new List<IFilterMetadata>() )
            {
                Exception = exception
            };
        }

        [Test]
        public async Task OnExceptionAsync_NotificationEmailFails_StillHandlesOriginalException()
        {
            var unitUnderTest = CreateFilter();
            var originalException = new InvalidOperationException( "Stripe update failed" );
            var context = CreateExceptionContext( originalException );
            mockEnvironment.Setup( e => e.EnvironmentName ).Returns( "Development" );
            mockEmailProvider.Setup( m => m.RenderEmailViewToStringAsync( EmailView.Generic, It.IsAny<string>() ) )
                .ReturnsAsync( "<html></html>" );
            mockEmailProvider.Setup( m => m.SendAsync( It.IsAny<EmailMessage>() ) )
                .ThrowsAsync( new InvalidOperationException( "535: Authentication failed" ) );

            await unitUnderTest.OnExceptionAsync( context );

            Assert.That( context.ExceptionHandled, Is.True );
            var result = context.Result as ObjectResult;
            Assert.That( result, Is.Not.Null );
            Assert.That( result.StatusCode, Is.EqualTo( 500 ) );
            Assert.That( result.Value, Is.SameAs( originalException ) );
        }

        [Test]
        public async Task OnExceptionAsync_NotificationEmailSucceeds_HandlesOriginalException()
        {
            var unitUnderTest = CreateFilter();
            var originalException = new InvalidOperationException( "Stripe update failed" );
            var context = CreateExceptionContext( originalException );
            mockEnvironment.Setup( e => e.EnvironmentName ).Returns( "Production" );
            mockEmailProvider.Setup( m => m.RenderEmailViewToStringAsync( EmailView.Generic, It.Is<string>( body => body.Contains( "Stripe update failed" ) && !body.Contains( "secret-token" ) && !body.Contains( "session=secret" ) ) ) )
                .ReturnsAsync( "<html></html>" );
            mockEmailProvider.Setup( m => m.SendAsync( It.IsAny<EmailMessage>() ) )
                .Returns( Task.CompletedTask );

            await unitUnderTest.OnExceptionAsync( context );

            Assert.That( context.ExceptionHandled, Is.True );
            var result = context.Result as ObjectResult;
            Assert.That( result, Is.Not.Null );
            Assert.That( result.StatusCode, Is.EqualTo( 500 ) );
            Assert.That( result.Value, Is.Null );
        }
    }
}
