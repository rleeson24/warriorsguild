using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using System;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Data.Models.Rings;
using WarriorsGuild.Data.Models.Rings.Status;
using WarriorsGuild.DataAccess;
using WarriorsGuild.Email;
using WarriorsGuild.Helpers.Utilities;
using WarriorsGuild.Providers;
using WarriorsGuild.Rings;
using WarriorsGuild.Rings.Mappers;
using WarriorsGuild.Storage;
using static WarriorsGuild.Tests.TestHelpers;

namespace WarriorsGuild.Tests.Rings
{
    [TestFixture]
    public class RingsProviderSubmitTests
    {
        private MockRepository mockRepository;
        private Mock<IRingMapper> mockRingMapper;
        private Mock<IUserProvider> mockUserProvider;
        private Mock<IBlobProvider> mockBlobProvider;
        private Mock<IEmailProvider> mockEmailProvider;
        private Mock<IHttpContextAccessor> mockHttpContextAccessor;
        private Mock<ILogger<RingsProvider>> mockLogger;
        private TestDateTimeProvider dateTimeProvider;
        private SqliteGuildDatabase database;

        [SetUp]
        public void SetUp()
        {
            this.mockRepository = new MockRepository( MockBehavior.Strict );
            this.mockRingMapper = this.mockRepository.Create<IRingMapper>();
            this.mockUserProvider = this.mockRepository.Create<IUserProvider>();
            this.mockBlobProvider = this.mockRepository.Create<IBlobProvider>();
            this.mockEmailProvider = this.mockRepository.Create<IEmailProvider>();
            this.mockHttpContextAccessor = this.mockRepository.Create<IHttpContextAccessor>();
            this.mockLogger = new Mock<ILogger<RingsProvider>>( MockBehavior.Loose );
            this.dateTimeProvider = new TestDateTimeProvider();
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
                new RingRepository( this.database.Context ),
                new ProofOfCompletionRepository( this.database.Context ),
                new AccountRepository( this.database.Context ),
                CreateQueryExecutor(),
                new UnitOfWork( this.database.Context ),
                this.mockRingMapper.Object,
                this.dateTimeProvider,
                this.mockUserProvider.Object,
                this.mockBlobProvider.Object,
                this.mockEmailProvider.Object,
                this.mockHttpContextAccessor.Object,
                this.mockLogger.Object );
        }

        [Test]
        public async Task SubmitForApprovalAsync_WithoutAnyCompletedRequirements_DoesNotInsertAnApproval()
        {
            var provider = this.CreateProvider();
            var userId = Guid.NewGuid();
            var ring = new Ring { Name = "Faith", Description = "A ring", Index = 1 };
            this.database.Context.Rings.Add( ring );
            await this.database.Context.SaveChangesAsync();

            var result = await provider.SubmitForApprovalAsync( userId, ring.Id, CancellationToken.None );

            Assert.IsFalse( result.Success );
            Assert.AreEqual( 0, await this.database.Context.RingApprovals.CountAsync() );
        }

        [Test]
        public async Task SubmitForApprovalAsync_WhenEveryRequirementIsComplete_InsertsAnApproval()
        {
            var provider = this.CreateProvider();
            var userId = Guid.NewGuid();
            var ring = await this.SeedCompletedRing( userId );

            var result = await provider.SubmitForApprovalAsync( userId, ring.Id, CancellationToken.None );

            Assert.IsTrue( result.Success );
            Assert.IsNotNull( result.Approval );
            Assert.AreEqual( 1, await this.database.Context.RingApprovals.CountAsync() );
        }

        [Test]
        public async Task SubmitForApprovalAsync_WhenAnApprovalIsPending_DoesNotInsertAnother()
        {
            var provider = this.CreateProvider();
            var userId = Guid.NewGuid();
            var ring = await this.SeedCompletedRing( userId );
            await provider.SubmitForApprovalAsync( userId, ring.Id, CancellationToken.None );

            var result = await provider.SubmitForApprovalAsync( userId, ring.Id, CancellationToken.None );

            Assert.IsFalse( result.Success );
            Assert.AreEqual( 1, await this.database.Context.RingApprovals.CountAsync() );
        }

        private async Task<Ring> SeedCompletedRing( Guid userId )
        {
            var ring = new Ring { Name = "Faith", Description = "A ring", Index = 1 };
            var requirement = new RingRequirement { ActionToComplete = "Finish", Index = 0, Weight = 100 };
            ring.Requirements.Add( requirement );
            this.database.Context.Rings.Add( ring );
            await this.database.Context.SaveChangesAsync();
            this.database.Context.RingStatuses.Add( new RingStatus
            {
                RingId = ring.Id,
                RingRequirementId = requirement.Id,
                UserId = userId,
                WarriorCompleted = DateTime.UtcNow
            } );
            await this.database.Context.SaveChangesAsync();
            return ring;
        }
    }
}
