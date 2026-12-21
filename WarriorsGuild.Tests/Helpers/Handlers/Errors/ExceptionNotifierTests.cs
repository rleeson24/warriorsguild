using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using System;
using System.Linq;
using System.Threading.Tasks;
using WarriorsGuild.Email;
using WarriorsGuild.Helpers.Handlers.Errors;
using System.Threading;

namespace WarriorsGuild.Tests.Helpers.Handlers.Errors
{
    [TestFixture]
    public class ExceptionNotifierTests
    {
        private MockRepository mockRepository;
        private Mock<IEmailProvider> mockEmailProvider;
        private Mock<ILogger<ExceptionNotifier>> mockLogger;

        [SetUp]
        public void SetUp()
        {
            this.mockRepository = new MockRepository( MockBehavior.Strict );
            this.mockEmailProvider = this.mockRepository.Create<IEmailProvider>();
            this.mockLogger = new Mock<ILogger<ExceptionNotifier>>( MockBehavior.Loose );
        }

        [TearDown]
        public void TearDown()
        {
            this.mockRepository.VerifyAll();
        }

        private ExceptionNotifier CreateNotifier()
        {
            return new ExceptionNotifier( this.mockEmailProvider.Object, this.mockLogger.Object );
        }

        private DefaultHttpContext CreateHttpContext()
        {
            var httpContext = new DefaultHttpContext();
            httpContext.Request.Headers[ "Authorization" ] = "Bearer secret-token";
            httpContext.Request.Headers[ "Cookie" ] = "session=secret";
            httpContext.Request.Headers[ "x-xsrf-token" ] = "csrf-secret";
            return httpContext;
        }

        [Test]
        public async Task NotifyAsync_NotificationEmailFails_DoesNotThrow()
        {
            var unitUnderTest = CreateNotifier();
            var originalException = new InvalidOperationException( "Stripe update failed" );
            mockEmailProvider.Setup( m => m.RenderEmailViewToStringAsync( EmailView.Generic, It.IsAny<string>(), It.IsAny<CancellationToken>() ) )
                .ReturnsAsync( "<html></html>" );
            mockEmailProvider.Setup( m => m.SendAsync( It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>() ) )
                .ThrowsAsync( new InvalidOperationException( "535: Authentication failed" ) );

            await unitUnderTest.NotifyAsync( CreateHttpContext(), originalException, "/api/PriceOptions/1/Activate", "tech@warriorsguild.com", "request-1", CancellationToken.None );
        }

        [Test]
        public async Task NotifyAsync_NotificationEmailSucceeds_RedactsSensitiveHeaders()
        {
            var unitUnderTest = CreateNotifier();
            var originalException = new InvalidOperationException( "Stripe update failed" );
            mockEmailProvider.Setup( m => m.RenderEmailViewToStringAsync( EmailView.Generic, It.Is<string>( body => body.Contains( "Stripe update failed" ) && !body.Contains( "secret-token" ) && !body.Contains( "session=secret" ) && !body.Contains( "csrf-secret" ) ), It.IsAny<CancellationToken>() ) )
                .ReturnsAsync( "<html></html>" );
            mockEmailProvider.Setup( m => m.SendAsync( It.Is<EmailMessage>( message => message.Recipients.Contains( "tech@warriorsguild.com" ) ), It.IsAny<CancellationToken>() ) )
                .Returns( Task.CompletedTask );

            await unitUnderTest.NotifyAsync( CreateHttpContext(), originalException, "/api/PriceOptions/1/Activate", "tech@warriorsguild.com", "request-1", CancellationToken.None );
        }
    }
}
