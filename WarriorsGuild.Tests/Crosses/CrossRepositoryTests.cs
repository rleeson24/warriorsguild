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
    public class CrossRepositoryTests
    {
        [Test]
        public async Task SaveAnswersAsync_FiltersAnswersByUser()
        {
            using ( var database = new SqliteGuildDatabase() )
            {
                var provider = CreateProvider( database );
                var crossId = Guid.NewGuid();
                var questionId = Guid.NewGuid();
                var firstUserId = Guid.NewGuid();
                var secondUserId = Guid.NewGuid();
                var cross = new Cross { Id = crossId, Name = "Faith", Description = "A cross", Index = 1 };
                cross.Questions = new List<CrossQuestion>();
                cross.Questions.Add( new CrossQuestion { Id = questionId, CrossId = crossId, Text = "Question", Index = 0 } );
                database.Context.Crosses.Add( cross );
                await database.Context.SaveChangesAsync();

                await provider.SaveAnswersAsync( crossId, firstUserId, new[]
                {
                    new CrossAnswerViewModel { CrossQuestionId = questionId, Answer = "first" }
                }, CancellationToken.None );
                await provider.SaveAnswersAsync( crossId, secondUserId, new[]
                {
                    new CrossAnswerViewModel { CrossQuestionId = questionId, Answer = "second" }
                }, CancellationToken.None );

                var answers = await database.Context.CrossAnswers.AsNoTracking().Where( a => a.CrossId == crossId ).ToListAsync();
                Assert.AreEqual( 2, answers.Count );
                Assert.AreEqual( "first", answers.Single( a => a.UserId == firstUserId ).Answer );
                Assert.AreEqual( "second", answers.Single( a => a.UserId == secondUserId ).Answer );
            }
        }

        [Test]
        public async Task SaveDayAnswersAsync_LeavesTheOtherUsersDayAnswersInPlace()
        {
            using ( var database = new SqliteGuildDatabase() )
            {
                var provider = CreateProvider( database );
                var crossId = Guid.NewGuid();
                var dayId = Guid.NewGuid();
                var questionId = Guid.NewGuid();
                var firstUserId = Guid.NewGuid();
                var secondUserId = Guid.NewGuid();
                database.Context.CrossDayAnswers.Add( new CrossDayAnswer
                {
                    CrossId = crossId,
                    DayId = dayId,
                    QuestionId = questionId,
                    UserId = firstUserId,
                    Answer = "kept"
                } );
                await database.Context.SaveChangesAsync();

                await provider.SaveAnswersAsync( crossId, dayId, secondUserId, new[]
                {
                    new CrossAnswerViewModel
                    {
                        CrossQuestionId = questionId,
                        Answer = "added"
                    }
                }, CancellationToken.None );

                var answers = await database.Context.CrossDayAnswers.AsNoTracking().Where( a => a.CrossId == crossId && a.DayId == dayId ).ToListAsync();
                Assert.AreEqual( "kept", answers.Single( a => a.UserId == firstUserId ).Answer );
                Assert.AreEqual( "added", answers.Single( a => a.UserId == secondUserId ).Answer );
            }
        }

        [Test]
        public async Task MarkCompleteAsync_WritesAFullCrossApproval()
        {
            using ( var database = new SqliteGuildDatabase() )
            {
                var provider = CreateProvider( database );
                var crossId = Guid.NewGuid();
                var userId = Guid.NewGuid();
                var dayId = Guid.NewGuid();
                database.Context.Crosses.Add( new Cross { Id = crossId, Name = "Faith", Description = "A cross", Index = 1 } );
                database.Context.CrossDays.Add( new CrossDay { DayId = dayId, CrossId = crossId, Passage = "John 1", Weight = 10, Index = 0, IsCheckpoint = true } );
                database.Context.CrossApprovals.Add( new CrossApproval { CrossId = crossId, UserId = userId, DayId = dayId, ApprovedAt = DateTime.UtcNow, CompletedAt = DateTime.UtcNow } );
                await database.Context.SaveChangesAsync();

                var result = await provider.CompleteAsync( crossId, userId, Array.Empty<CrossAnswerViewModel>(), CancellationToken.None );

                Assert.AreEqual( crossId, result.CrossId );
                Assert.AreEqual( userId, result.UserId );
                Assert.AreEqual( 100, result.PercentComplete );
                Assert.IsNull( result.DayId );
                Assert.IsTrue( result.CompletedAt <= DateTime.UtcNow );
                Assert.AreEqual( 2, await database.Context.CrossApprovals.CountAsync() );
            }
        }

        [Test]
        public async Task MarkDayCompleteAsync_WritesADayApproval()
        {
            using ( var database = new SqliteGuildDatabase() )
            {
                var provider = CreateProvider( database );
                var crossId = Guid.NewGuid();
                var dayId = Guid.NewGuid();
                var userId = Guid.NewGuid();
                database.Context.Crosses.Add( new Cross { Id = crossId, Name = "Faith", Description = "A cross", Index = 1 } );
                database.Context.CrossDays.Add( new CrossDay { DayId = dayId, CrossId = crossId, Passage = "John 1", Weight = 10, Index = 0, IsCheckpoint = true } );
                await database.Context.SaveChangesAsync();

                var result = await provider.CompleteDayAsync( crossId, userId, Array.Empty<CrossAnswerViewModel>(), dayId, CancellationToken.None );

                Assert.AreEqual( crossId, result.CrossId );
                Assert.AreEqual( userId, result.UserId );
                Assert.AreEqual( dayId, result.DayId );
                Assert.IsTrue( result.CompletedAt <= DateTime.UtcNow );
                Assert.AreEqual( 1, await database.Context.CrossApprovals.CountAsync() );
            }
        }

        private CrossProvider CreateProvider( SqliteGuildDatabase database )
        {
            return new CrossProvider(
                new CrossRepository( database.Context ),
                new AccountRepository( database.Context ),
                CreateQueryExecutor(),
                new UnitOfWork( database.Context ),
                new Mock<ICrossMapper>( MockBehavior.Loose ).Object,
                new Mock<IBlobProvider>( MockBehavior.Loose ).Object,
                new Mock<IEmailProvider>( MockBehavior.Loose ).Object,
                new Mock<IHttpContextAccessor>( MockBehavior.Loose ).Object,
                new TestDateTimeProvider(),
                new Mock<ILogger<CrossProvider>>( MockBehavior.Loose ).Object );
        }
    }
}
