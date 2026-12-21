using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Moq;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using WarriorsGuild.Helpers.Handlers.Errors;
using System.Threading;

namespace WarriorsGuild.Tests.Helpers.Handlers.Errors
{
    [TestFixture]
    public class HttpResponseExceptionFilterTests
    {
        private MockRepository mockRepository;
        private Mock<IExceptionNotifier> mockExceptionNotifier;
        private Mock<IWebHostEnvironment> mockEnvironment;

        [SetUp]
        public void SetUp()
        {
            this.mockRepository = new MockRepository( MockBehavior.Strict );
            this.mockExceptionNotifier = this.mockRepository.Create<IExceptionNotifier>();
            this.mockEnvironment = this.mockRepository.Create<IWebHostEnvironment>();
        }

        [TearDown]
        public void TearDown()
        {
            this.mockRepository.VerifyAll();
        }

        private HttpResponseExceptionFilter CreateFilter()
        {
            return new HttpResponseExceptionFilter( this.mockExceptionNotifier.Object, this.mockEnvironment.Object );
        }

        private ExceptionContext CreateExceptionContext( Exception exception )
        {
            var httpContext = new DefaultHttpContext();
            httpContext.Request.Path = "/api/PriceOptions/1/Activate";
            var actionContext = new ActionContext( httpContext, new RouteData(), new ActionDescriptor() );
            return new ExceptionContext( actionContext, new List<IFilterMetadata>() )
            {
                Exception = exception
            };
        }

        [Test]
        public async Task OnExceptionAsync_Development_ReturnsOriginalException()
        {
            var unitUnderTest = CreateFilter();
            var originalException = new InvalidOperationException( "Stripe update failed" );
            var context = CreateExceptionContext( originalException );
            mockEnvironment.Setup( e => e.EnvironmentName ).Returns( "Development" );
            mockExceptionNotifier.Setup( n => n.NotifyAsync( context.HttpContext, originalException, "/api/PriceOptions/1/Activate", "tech@warriorsguild.com", It.IsAny<string>(), It.IsAny<CancellationToken>() ) )
                .Returns( Task.CompletedTask );

            await unitUnderTest.OnExceptionAsync( context );

            Assert.That( context.ExceptionHandled, Is.True );
            var result = context.Result as ObjectResult;
            Assert.That( result, Is.Not.Null );
            Assert.That( result.StatusCode, Is.EqualTo( 500 ) );
            Assert.That( result.Value, Is.SameAs( originalException ) );
        }

        [Test]
        public async Task OnExceptionAsync_Production_ReturnsEmptyErrorResult()
        {
            var unitUnderTest = CreateFilter();
            var originalException = new InvalidOperationException( "Stripe update failed" );
            var context = CreateExceptionContext( originalException );
            mockEnvironment.Setup( e => e.EnvironmentName ).Returns( "Production" );
            mockExceptionNotifier.Setup( n => n.NotifyAsync( context.HttpContext, originalException, "/api/PriceOptions/1/Activate", "tech@warriorsguild.com", It.IsAny<string>(), It.IsAny<CancellationToken>() ) )
                .Returns( Task.CompletedTask );

            await unitUnderTest.OnExceptionAsync( context );

            Assert.That( context.ExceptionHandled, Is.True );
            var result = context.Result as ObjectResult;
            Assert.That( result, Is.Not.Null );
            Assert.That( result.StatusCode, Is.EqualTo( 500 ) );
            Assert.That( result.Value, Is.Null );
        }

        [Test]
        public async Task OnExceptionAsync_RequestAborted_SkipsNotificationAndDoesNotHandle()
        {
            var unitUnderTest = CreateFilter();
            var originalException = new OperationCanceledException();
            var context = CreateExceptionContext( originalException );
            using ( var cts = new CancellationTokenSource() )
            {
                cts.Cancel();
                context.HttpContext.RequestAborted = cts.Token;

                await unitUnderTest.OnExceptionAsync( context );

                Assert.That( context.ExceptionHandled, Is.False );
                Assert.That( context.Result, Is.Null );
            }
        }
    }
}
