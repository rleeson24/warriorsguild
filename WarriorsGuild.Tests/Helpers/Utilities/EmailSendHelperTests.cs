using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using System;
using System.Threading.Tasks;
using WarriorsGuild.Email;
using WarriorsGuild.Helpers.Utilities;
using System.Threading;

namespace WarriorsGuild.Tests.Helpers.Utilities
{
    [TestFixture]
    public class EmailSendHelperTests
    {
        private MockRepository mockRepository;
        private Mock<IEmailProvider> mockEmailProvider;
        private Mock<ILogger<EmailSendHelper>> mockLogger;

        [SetUp]
        public void SetUp()
        {
            this.mockRepository = new MockRepository( MockBehavior.Strict );
            this.mockEmailProvider = this.mockRepository.Create<IEmailProvider>();
            this.mockLogger = new Mock<ILogger<EmailSendHelper>>( MockBehavior.Loose );
        }

        [TearDown]
        public void TearDown()
        {
            this.mockRepository.VerifyAll();
        }

        private EmailSendHelper CreateHelper()
        {
            return new EmailSendHelper( this.mockEmailProvider.Object, this.mockLogger.Object );
        }

        [Test]
        public async Task TrySendAsync_SendSucceeds_ReturnsTrue()
        {
            var unitUnderTest = CreateHelper();
            mockEmailProvider.Setup( m => m.SendAsync( "subject", "body", "user@example.com", EmailView.Generic, It.IsAny<CancellationToken>() ) )
                .Returns( Task.CompletedTask );

            var sent = await unitUnderTest.TrySendAsync( "subject", "body", "user@example.com", EmailView.Generic, "failed", CancellationToken.None );

            Assert.That( sent, Is.True );
        }

        [Test]
        public async Task TrySendAsync_SendFails_ReturnsFalse()
        {
            var unitUnderTest = CreateHelper();
            mockEmailProvider.Setup( m => m.SendAsync( "subject", "body", "user@example.com", EmailView.Generic, It.IsAny<CancellationToken>() ) )
                .ThrowsAsync( new InvalidOperationException( "535: Authentication failed" ) );

            var sent = await unitUnderTest.TrySendAsync( "subject", "body", "user@example.com", EmailView.Generic, "failed", CancellationToken.None );

            Assert.That( sent, Is.False );
        }
    }
}
