using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using System;
using System.Threading.Tasks;
using WarriorsGuild.Data.Models.Rings;
using WarriorsGuild.Email;
using WarriorsGuild.Helpers.Utilities;
using WarriorsGuild.Providers;
using WarriorsGuild.Rings;
using WarriorsGuild.Rings.Mappers;
using WarriorsGuild.Storage;

namespace WarriorsGuild.Tests.Rings
{
    [TestFixture]
    public class RingsProviderSubmitTests
    {
        private MockRepository mockRepository;
        private Mock<IRingRepository> mockRingRepository;
        private Mock<IRingMapper> mockRingMapper;
        private Mock<IDateTimeProvider> mockDateTimeProvider;
        private Mock<IUserProvider> mockUserProvider;
        private Mock<IBlobProvider> mockBlobProvider;
        private Mock<IEmailProvider> mockEmailProvider;
        private Mock<IHttpContextAccessor> mockHttpContextAccessor;
        private Mock<ILogger<RingsProvider>> mockLogger;
        private SqliteGuildDatabase database;

        [SetUp]
        public void SetUp()
        {
            this.mockRepository = new MockRepository( MockBehavior.Strict );
            this.mockRingRepository = this.mockRepository.Create<IRingRepository>();
            this.mockRingMapper = this.mockRepository.Create<IRingMapper>();
            this.mockDateTimeProvider = this.mockRepository.Create<IDateTimeProvider>();
            this.mockUserProvider = this.mockRepository.Create<IUserProvider>();
            this.mockBlobProvider = this.mockRepository.Create<IBlobProvider>();
            this.mockEmailProvider = this.mockRepository.Create<IEmailProvider>();
            this.mockHttpContextAccessor = this.mockRepository.Create<IHttpContextAccessor>();
            this.mockLogger = new Mock<ILogger<RingsProvider>>( MockBehavior.Loose );
            this.database = new SqliteGuildDatabase();
        }

        [TearDown]
        public void TearDown()
        {
            this.mockRepository.VerifyAll();
            this.database.Dispose();
        }

        private RingsProvider CreateProvider()
        {
            return new RingsProvider(
                this.database.Context,
                this.mockRingRepository.Object,
                this.mockRingMapper.Object,
                this.mockDateTimeProvider.Object,
                this.mockUserProvider.Object,
                this.mockBlobProvider.Object,
                this.mockEmailProvider.Object,
                this.mockHttpContextAccessor.Object,
                this.mockLogger.Object );
        }

        [Test]
        public async Task SubmitForApprovalAsync_WithoutAnyCompletedRequirements_InsertsAnApproval()
        {
            var provider = this.CreateProvider();
            var userId = Guid.NewGuid();
            var ring = new Ring { Name = "Faith", Description = "A ring", Index = 1 };
            this.database.Context.Rings.Add( ring );
            await this.database.Context.SaveChangesAsync();

            var result = await provider.SubmitForApprovalAsync( userId, ring.Id );

            Assert.IsNotNull( result );
            Assert.AreEqual( 1, await this.database.Context.RingApprovals.CountAsync() );
            Assert.IsNull( result.ApprovedAt );
        }

        [Test]
        public async Task SubmitForApprovalAsync_WhenAnApprovalIsPending_DoesNotInsertAnother()
        {
            var provider = this.CreateProvider();
            var userId = Guid.NewGuid();
            var ring = new Ring { Name = "Faith", Description = "A ring", Index = 1 };
            this.database.Context.Rings.Add( ring );
            await this.database.Context.SaveChangesAsync();
            await provider.SubmitForApprovalAsync( userId, ring.Id );

            var result = await provider.SubmitForApprovalAsync( userId, ring.Id );

            Assert.IsNull( result );
            Assert.AreEqual( 1, await this.database.Context.RingApprovals.CountAsync() );
        }
    }
}
