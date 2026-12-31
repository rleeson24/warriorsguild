using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Crosses;
using WarriorsGuild.Crosses.Mappers;
using WarriorsGuild.Crosses.Models;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Data.Models.Crosses;
using WarriorsGuild.Data.Models.Crosses.Status;
using WarriorsGuild.DataAccess;
using WarriorsGuild.Email;
using WarriorsGuild.Storage;
using static WarriorsGuild.Tests.TestHelpers;

namespace WarriorsGuild.Tests.Crosses
{
    [TestFixture]
    public class CrossProviderTests
    {
        private MockRepository mockRepository;
        private Mock<ICrossMapper> mockCrossMapper;
        private Mock<IBlobProvider> mockBlobProvider;
        private Mock<IEmailProvider> mockEmailProvider;
        private Mock<IHttpContextAccessor> mockHttpContextAccessor;
        private Mock<ILogger<CrossProvider>> mockLogger;
        private TestDateTimeProvider dateTimeProvider;
        private SqliteGuildDatabase database;

        [SetUp]
        public void SetUp()
        {
            this.mockRepository = new MockRepository( MockBehavior.Strict );
            this.mockCrossMapper = this.mockRepository.Create<ICrossMapper>();
            this.mockBlobProvider = this.mockRepository.Create<IBlobProvider>();
            this.mockEmailProvider = this.mockRepository.Create<IEmailProvider>();
            this.mockHttpContextAccessor = this.mockRepository.Create<IHttpContextAccessor>();
            this.mockLogger = new Mock<ILogger<CrossProvider>>( MockBehavior.Loose );
            this.dateTimeProvider = new TestDateTimeProvider();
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
                new CrossRepository( this.database.Context ),
                new AccountRepository( this.database.Context ),
                CreateQueryExecutor(),
                new UnitOfWork( this.database.Context ),
                this.mockCrossMapper.Object,
                this.mockBlobProvider.Object,
                this.mockEmailProvider.Object,
                this.mockHttpContextAccessor.Object,
                this.dateTimeProvider,
                this.mockLogger.Object );
        }

        [Test]
        public async Task ListAsync_SetsPinAndCompleteFlagsFromRawRows()
        {
            var provider = this.CreateProvider();
            var userId = Guid.NewGuid();
            var pinned = new Cross { Name = "Pinned", Description = "A cross", Index = 1 };
            var completed = new Cross { Name = "Completed", Description = "A cross", Index = 2 };
            this.database.Context.Crosses.AddRange( pinned, completed );
            await this.database.Context.SaveChangesAsync();
            this.database.Context.PinnedCrosses.Add( new PinnedCross { UserId = userId, CrossId = pinned.Id, Cross = pinned } );
            this.database.Context.CrossApprovals.Add( new CrossApproval
            {
                UserId = userId,
                CrossId = completed.Id,
                ApprovedAt = DateTime.UtcNow,
                CompletedAt = DateTime.UtcNow,
                PercentComplete = 100
            } );
            await this.database.Context.SaveChangesAsync();

            var result = (await provider.ListAsync( userId, CancellationToken.None )).ToArray();

            Assert.IsTrue( result.Single( c => c.Id == pinned.Id ).IsPinned );
            Assert.IsFalse( result.Single( c => c.Id == pinned.Id ).IsCompleted );
            Assert.IsTrue( result.Single( c => c.Id == completed.Id ).IsCompleted );
            Assert.IsFalse( result.Single( c => c.Id == completed.Id ).IsPinned );
        }

        [Test]
        public async Task GetPinnedCrosses_KeepsIncompleteAndUnsubmittedPinsAndDropsSubmittedHundredPercentPins()
        {
            var provider = this.CreateProvider();
            var userId = Guid.NewGuid();
            var incomplete = CreatePinnedCross( userId, "Incomplete", completeDay: false, approval: null );
            var unsubmitted = CreatePinnedCross( userId, "Unsubmitted", completeDay: true, approval: null );
            var submitted = CreatePinnedCross( userId, "Submitted", completeDay: true, approval: new CrossApproval
            {
                UserId = userId,
                CompletedAt = DateTime.UtcNow,
                PercentComplete = 100
            } );
            await this.database.Context.SaveChangesAsync();

            var result = (await provider.GetPinnedCrosses( userId, CancellationToken.None )).ToArray();

            Assert.AreEqual( 2, result.Length );
            Assert.AreEqual( 0, result.Single( c => c.CrossId == incomplete.Id ).PercentComplete );
            Assert.AreEqual( 50, result.Single( c => c.CrossId == unsubmitted.Id ).PercentComplete );
            Assert.IsFalse( result.Any( c => c.CrossId == submitted.Id ) );
        }

        private Cross CreatePinnedCross( Guid userId, string name, bool completeDay, CrossApproval approval )
        {
            var cross = new Cross { Name = name, Description = "A cross", Index = 1 };
            var dayId = Guid.NewGuid();
            this.database.Context.Crosses.Add( cross );
            this.database.Context.SaveChanges();
            this.database.Context.CrossDays.Add( new CrossDay { DayId = dayId, CrossId = cross.Id, Passage = "John 1", Weight = 10, Index = 0 } );
            this.database.Context.PinnedCrosses.Add( new PinnedCross { UserId = userId, CrossId = cross.Id, Cross = cross } );
            if ( completeDay )
            {
                this.database.Context.CrossDayStatuses.Add( new CrossDayStatus { DayId = dayId, UserId = userId, CompletedAt = DateTime.UtcNow } );
            }
            if ( approval != null )
            {
                approval.CrossId = cross.Id;
                this.database.Context.CrossApprovals.Add( approval );
            }
            return cross;
        }

        [Test]
        public async Task GetWarriorIdsWithPendingApprovalsAsync_ReturnsWarriorsWithUnapprovedCrosses()
        {
            var provider = this.CreateProvider();
            var pendingWarrior = Guid.NewGuid();
            var approvedWarrior = Guid.NewGuid();
            var pendingCross = new Cross { Name = "Pending", Description = "A cross", Index = 1 };
            var approvedCross = new Cross { Name = "Approved", Description = "A cross", Index = 2 };
            this.database.Context.Crosses.AddRange( pendingCross, approvedCross );
            await this.database.Context.SaveChangesAsync();
            this.database.Context.CrossApprovals.Add( new CrossApproval { UserId = pendingWarrior, CrossId = pendingCross.Id, CompletedAt = DateTime.UtcNow, PercentComplete = 100 } );
            this.database.Context.CrossApprovals.Add( new CrossApproval { UserId = approvedWarrior, CrossId = approvedCross.Id, CompletedAt = DateTime.UtcNow, ApprovedAt = DateTime.UtcNow, PercentComplete = 100 } );
            await this.database.Context.SaveChangesAsync();

            var result = await provider.GetWarriorIdsWithPendingApprovalsAsync( new[] { pendingWarrior, approvedWarrior }, CancellationToken.None );

            Assert.AreEqual( pendingWarrior, result.Single() );
        }

        [Test]
        public async Task CompleteAsync_WithNoApprovalRows_DoesNotMarkComplete()
        {
            var provider = this.CreateProvider();
            var crossId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            this.database.Context.Crosses.Add( new Cross { Id = crossId, Name = "Faith", Description = "A cross", Index = 1 } );
            await this.database.Context.SaveChangesAsync();

            var result = await provider.CompleteAsync( crossId, userId, Array.Empty<CrossAnswerViewModel>(), CancellationToken.None );

            Assert.IsNull( result );
        }

        [Test]
        public async Task CompleteAsync_WhenEveryApprovalIsApproved_MarksCompleteAndNotifiesGuardians()
        {
            var provider = this.CreateProvider();
            var crossId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            var dayId = Guid.NewGuid();
            this.database.Context.Crosses.Add( new Cross { Id = crossId, Name = "Faith", Description = "A cross", Index = 1 } );
            this.database.Context.CrossDays.Add( new CrossDay { DayId = dayId, CrossId = crossId, Passage = "John 1", Weight = 10, Index = 0, IsCheckpoint = true } );
            this.database.Context.CrossApprovals.Add( new CrossApproval { CrossId = crossId, UserId = userId, DayId = dayId, ApprovedAt = DateTime.UtcNow, CompletedAt = DateTime.UtcNow } );
            await this.database.Context.SaveChangesAsync();
            this.PrepareGuardianNotification( crossId, userId );

            var result = await provider.CompleteAsync( crossId, userId, Array.Empty<CrossAnswerViewModel>(), CancellationToken.None );

            Assert.IsNotNull( result );
            Assert.AreEqual( 100, result.PercentComplete );
            Assert.AreEqual( userId, result.UserId );
        }

        [Test]
        public async Task CompleteAsync_WithAnUnapprovedDay_DoesNotMarkComplete()
        {
            var provider = this.CreateProvider();
            var crossId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            var dayId = Guid.NewGuid();
            this.database.Context.Crosses.Add( new Cross { Id = crossId, Name = "Faith", Description = "A cross", Index = 1 } );
            this.database.Context.CrossDays.Add( new CrossDay { DayId = dayId, CrossId = crossId, Passage = "John 1", Weight = 10, Index = 0, IsCheckpoint = true } );
            this.database.Context.CrossApprovals.Add( new CrossApproval { CrossId = crossId, UserId = userId, DayId = dayId, CompletedAt = DateTime.UtcNow } );
            await this.database.Context.SaveChangesAsync();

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
            this.database.Context.Crosses.Add( new Cross { Id = crossId, Name = "Faith", Description = "A cross", Index = 1 } );
            this.database.Context.CrossDays.Add( new CrossDay { DayId = dayId, CrossId = crossId, Passage = "John 1", Weight = 10, Index = 0, IsCheckpoint = true } );
            await this.database.Context.SaveChangesAsync();
            this.PrepareGuardianNotification( crossId, userId );

            var result = await provider.CompleteDayAsync( crossId, userId, Array.Empty<CrossAnswerViewModel>(), dayId, CancellationToken.None );

            Assert.IsNotNull( result );
            Assert.AreEqual( dayId, result.DayId );
        }

        [Test]
        public async Task CompleteDayAsync_WhenTheDayIsNotACheckpoint_DoesNotMarkTheDayComplete()
        {
            var provider = this.CreateProvider();
            var crossId = Guid.NewGuid();
            var dayId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            this.database.Context.Crosses.Add( new Cross { Id = crossId, Name = "Faith", Description = "A cross", Index = 1 } );
            this.database.Context.CrossDays.Add( new CrossDay { DayId = dayId, CrossId = crossId, Passage = "John 1", Weight = 10, Index = 0, IsCheckpoint = false } );
            await this.database.Context.SaveChangesAsync();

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

        private void PrepareGuardianNotification( Guid crossId, Guid userId )
        {
            if ( !this.database.Context.Crosses.Any( c => c.Id == crossId ) )
            {
                this.database.Context.Crosses.Add( new Cross { Id = crossId, Name = "Faith", Description = "A cross", Index = 1 } );
            }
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
            var httpContext = new DefaultHttpContext();
            httpContext.Request.Scheme = "https";
            httpContext.Request.Host = new HostString( "guild.test" );
            this.mockHttpContextAccessor.Setup( m => m.HttpContext ).Returns( httpContext );
            this.mockEmailProvider.Setup( m => m.SendAsync( It.IsAny<string>(), It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), EmailView.Generic, It.IsAny<CancellationToken>() ) ).Returns( Task.CompletedTask );
        }
    }
}
