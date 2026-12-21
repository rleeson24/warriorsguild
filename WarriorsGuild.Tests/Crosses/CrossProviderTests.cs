using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using WarriorsGuild.Crosses;
using WarriorsGuild.Crosses.Mappers;
using WarriorsGuild.Crosses.Models;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Data.Models.Crosses;
using WarriorsGuild.Data.Models.Crosses.Status;
using WarriorsGuild.Email;
using WarriorsGuild.Storage;
using System.Threading;

namespace WarriorsGuild.Tests.Crosses
{
    [TestFixture]
    public class CrossProviderTests
    {
        private MockRepository mockRepository;
        private Mock<ICrossRepository> mockCrossRepository;
        private Mock<ICrossMapper> mockCrossMapper;
        private Mock<IBlobProvider> mockBlobProvider;
        private Mock<IEmailProvider> mockEmailProvider;
        private Mock<IHttpContextAccessor> mockHttpContextAccessor;
        private Mock<ILogger<CrossProvider>> mockLogger;
        private SqliteGuildDatabase database;

        [SetUp]
        public void SetUp()
        {
            this.mockRepository = new MockRepository( MockBehavior.Strict );
            this.mockCrossRepository = this.mockRepository.Create<ICrossRepository>();
            this.mockCrossMapper = this.mockRepository.Create<ICrossMapper>();
            this.mockBlobProvider = this.mockRepository.Create<IBlobProvider>();
            this.mockEmailProvider = this.mockRepository.Create<IEmailProvider>();
            this.mockHttpContextAccessor = this.mockRepository.Create<IHttpContextAccessor>();
            this.mockLogger = new Mock<ILogger<CrossProvider>>( MockBehavior.Loose );
            this.database = new SqliteGuildDatabase();
        }

        [TearDown]
        public void TearDown()
        {
            this.mockRepository.VerifyAll();
            this.database.Dispose();
        }

        private CrossProvider CreateProvider()
        {
            return new CrossProvider(
                this.database.Context,
                this.mockCrossRepository.Object,
                this.mockCrossMapper.Object,
                this.mockBlobProvider.Object,
                this.mockEmailProvider.Object,
                this.mockHttpContextAccessor.Object,
                this.mockLogger.Object );
        }

        [Test]
        public async Task CompleteAsync_WithNoApprovalRows_DoesNotMarkComplete()
        {
            var provider = this.CreateProvider();
            var crossId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            this.mockCrossRepository.Setup( m => m.SaveAnswersAsync( crossId, It.IsAny<IEnumerable<CrossAnswer>>(), It.IsAny<CancellationToken>() ) ).Returns( Task.CompletedTask );
            this.mockCrossRepository.Setup( m => m.GetApprovalRecords( crossId, userId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( Array.Empty<CrossApproval>() );

            var result = await provider.CompleteAsync( crossId, userId, Array.Empty<CrossAnswerViewModel>(), CancellationToken.None );

            Assert.IsNull( result );
        }

        [Test]
        public async Task CompleteAsync_WhenEveryApprovalIsApproved_MarksCompleteAndNotifiesGuardians()
        {
            var provider = this.CreateProvider();
            var crossId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            var approved = new CrossApproval { CrossId = crossId, UserId = userId, DayId = Guid.NewGuid(), ApprovedAt = DateTime.UtcNow, CompletedAt = DateTime.UtcNow };
            var marked = new CrossApproval { CrossId = crossId, UserId = userId, PercentComplete = 100, CompletedAt = DateTime.UtcNow };
            this.mockCrossRepository.Setup( m => m.SaveAnswersAsync( crossId, It.IsAny<IEnumerable<CrossAnswer>>(), It.IsAny<CancellationToken>() ) ).Returns( Task.CompletedTask );
            this.mockCrossRepository.Setup( m => m.GetApprovalRecords( crossId, userId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( new[] { approved } );
            this.mockCrossRepository.Setup( m => m.MarkCompleteAsync( crossId, userId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( marked );
            this.PrepareGuardianNotification( crossId, userId );

            var result = await provider.CompleteAsync( crossId, userId, Array.Empty<CrossAnswerViewModel>(), CancellationToken.None );

            Assert.AreSame( marked, result );
        }

        [Test]
        public async Task CompleteAsync_WithAnUnapprovedDay_DoesNotMarkComplete()
        {
            var provider = this.CreateProvider();
            var crossId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            var pending = new CrossApproval { CrossId = crossId, UserId = userId, DayId = Guid.NewGuid(), CompletedAt = DateTime.UtcNow };
            this.mockCrossRepository.Setup( m => m.SaveAnswersAsync( crossId, It.IsAny<IEnumerable<CrossAnswer>>(), It.IsAny<CancellationToken>() ) ).Returns( Task.CompletedTask );
            this.mockCrossRepository.Setup( m => m.GetApprovalRecords( crossId, userId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( new[] { pending } );

            var result = await provider.CompleteAsync( crossId, userId, Array.Empty<CrossAnswerViewModel>(), CancellationToken.None );

            Assert.IsNull( result );
        }

        [Test]
        public async Task CompleteDayAsync_WhenTheDayIsACheckpoint_MarksTheDayComplete()
        {
            var provider = this.CreateProvider();
            var crossId = Guid.NewGuid();
            var dayId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            var marked = new CrossApproval { CrossId = crossId, UserId = userId, DayId = dayId, CompletedAt = DateTime.UtcNow };
            this.SetupDayCompletion( crossId, dayId, userId, isCheckpoint: true );
            this.mockCrossRepository.Setup( m => m.MarkDayCompleteAsync( crossId, userId, dayId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( marked );
            this.PrepareGuardianNotification( crossId, userId );

            var result = await provider.CompleteDayAsync( crossId, userId, Array.Empty<CrossAnswerViewModel>(), dayId, CancellationToken.None );

            Assert.AreSame( marked, result );
        }

        [Test]
        public async Task CompleteDayAsync_WhenTheDayIsNotACheckpoint_DoesNotMarkTheDayComplete()
        {
            var provider = this.CreateProvider();
            var crossId = Guid.NewGuid();
            var dayId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            this.SetupDayCompletion( crossId, dayId, userId, isCheckpoint: false );

            var result = await provider.CompleteDayAsync( crossId, userId, Array.Empty<CrossAnswerViewModel>(), dayId, CancellationToken.None );

            Assert.IsNull( result );
        }

        [Test]
        public async Task ConfirmCompleteAsync_SetsApprovedAtOnlyWhenTheUserIdMatches()
        {
            var provider = this.CreateProvider();
            var crossId = Guid.NewGuid();
            var warriorId = Guid.NewGuid();
            var otherUserId = Guid.NewGuid();
            this.database.Context.Crosses.Add( new Cross { Id = crossId, Name = "Faith", Description = "A cross", Index = 1 } );
            var approval = new CrossApproval
            {
                CrossId = crossId,
                UserId = warriorId,
                PercentComplete = 100,
                CompletedAt = DateTime.UtcNow
            };
            this.database.Context.CrossApprovals.Add( approval );
            await this.database.Context.SaveChangesAsync();

            await provider.ConfirmCompleteAsync( approval.Id, otherUserId, CancellationToken.None );

            var afterOtherUser = await this.database.Context.CrossApprovals.AsNoTracking().SingleAsync( a => a.Id == approval.Id );
            Assert.IsNull( afterOtherUser.ApprovedAt );

            await provider.ConfirmCompleteAsync( approval.Id, warriorId, CancellationToken.None );

            var afterWarrior = await this.database.Context.CrossApprovals.AsNoTracking().SingleAsync( a => a.Id == approval.Id );
            Assert.IsNotNull( afterWarrior.ApprovedAt );
        }

        [Test]
        public async Task ReturnAsync_ReturnsTheMostRecentApprovedCrossRecord()
        {
            var provider = this.CreateProvider();
            var crossId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            this.database.Context.Crosses.Add( new Cross { Id = crossId, Name = "Faith", Description = "A cross", Index = 1 } );
            var older = new CrossApproval
            {
                CrossId = crossId,
                UserId = userId,
                PercentComplete = 100,
                CompletedAt = DateTime.UtcNow.AddDays( -3 ),
                ApprovedAt = DateTime.UtcNow.AddDays( -2 )
            };
            var newest = new CrossApproval
            {
                CrossId = crossId,
                UserId = userId,
                PercentComplete = 100,
                CompletedAt = DateTime.UtcNow.AddDays( -2 ),
                ApprovedAt = DateTime.UtcNow.AddDays( -1 )
            };
            var pending = new CrossApproval
            {
                CrossId = crossId,
                UserId = userId,
                PercentComplete = 100,
                CompletedAt = DateTime.UtcNow
            };
            this.database.Context.CrossApprovals.AddRange( older, newest, pending );
            await this.database.Context.SaveChangesAsync();

            var returned = await provider.ReturnAsync( crossId, userId, "needs work", CancellationToken.None );

            Assert.IsTrue( returned );
            var rows = await this.database.Context.CrossApprovals.AsNoTracking().ToListAsync();
            Assert.IsNotNull( rows.Single( a => a.Id == newest.Id ).ReturnedTs );
            Assert.AreEqual( "needs work", rows.Single( a => a.Id == newest.Id ).ReturnedReason );
            Assert.IsNull( rows.Single( a => a.Id == older.Id ).ReturnedTs );
            Assert.IsNull( rows.Single( a => a.Id == pending.Id ).ReturnedTs );
        }

        private void SetupDayCompletion( Guid crossId, Guid dayId, Guid userId, bool isCheckpoint )
        {
            this.mockCrossRepository.Setup( m => m.GetApprovalRecords( crossId, userId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( Array.Empty<CrossApproval>() );
            this.mockCrossRepository.Setup( m => m.SaveDayAnswersAsync( crossId, dayId, userId, It.IsAny<IEnumerable<CrossDayAnswer>>(), It.IsAny<CancellationToken>() ) ).Returns( Task.CompletedTask );
            this.mockCrossRepository.Setup( m => m.SaveDayStatusIfNotExists( crossId, dayId, userId, It.IsAny<CancellationToken>() ) ).Returns( Task.CompletedTask );
            this.mockCrossRepository.Setup( m => m.GetDay( dayId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( new CrossDay
            {
                DayId = dayId,
                CrossId = crossId,
                Passage = "John 1",
                Weight = 10,
                Index = 0,
                IsCheckpoint = isCheckpoint
            } );
        }

        private void PrepareGuardianNotification( Guid crossId, Guid userId )
        {
            this.database.Context.Crosses.Add( new Cross { Id = crossId, Name = "Faith", Description = "A cross", Index = 1 } );
            this.database.Context.Users.Add( new ApplicationUser
            {
                Id = userId.ToString(),
                UserName = "warrior@example.com",
                Email = "warrior@example.com",
                FirstName = "Ada",
                LastName = "Lovelace",
                BirthDate = new DateTime( 2010, 1, 1 )
            } );
            this.database.Context.SaveChanges();
            this.mockCrossRepository.Setup( m => m.GetTotalCompletedPercent( crossId, userId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( 40 );
            var httpContext = new DefaultHttpContext();
            httpContext.Request.Scheme = "https";
            httpContext.Request.Host = new HostString( "guild.test" );
            this.mockHttpContextAccessor.Setup( m => m.HttpContext ).Returns( httpContext );
            this.mockEmailProvider.Setup( m => m.SendAsync( It.IsAny<string>(), It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), EmailView.Generic, It.IsAny<CancellationToken>() ) ).Returns( Task.CompletedTask );
        }
    }
}
