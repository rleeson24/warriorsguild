using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using WarriorsGuild.Crosses;
using WarriorsGuild.Data.Models.Crosses;
using WarriorsGuild.Data.Models.Crosses.Status;

namespace WarriorsGuild.Tests.Crosses
{
    [TestFixture]
    public class CrossRepositoryTests
    {
        [Test]
        public async Task SaveAnswersAsync_FiltersAnswersByUser()
        {
            // SaveAnswersAsync loads every answer for the cross and matches on question id only.
            // A second user hits the first user's key, so the save throws and does not store a separate answer.
            using ( var database = new SqliteGuildDatabase() )
            {
                var repository = new CrossRepository( database.Context );
                var crossId = Guid.NewGuid();
                var questionId = Guid.NewGuid();
                var firstUserId = Guid.NewGuid();
                var secondUserId = Guid.NewGuid();
                var cross = new Cross { Id = crossId, Name = "Faith", Description = "A cross", Index = 1 };
                cross.Questions = new List<CrossQuestion>();
                cross.Questions.Add( new CrossQuestion { Id = questionId, CrossId = crossId, Text = "Question", Index = 0 } );
                database.Context.Crosses.Add( cross );
                await database.Context.SaveChangesAsync();

                await repository.SaveAnswersAsync( crossId, new[]
                {
                    new CrossAnswer { CrossId = crossId, CrossQuestionId = questionId, UserId = firstUserId, Answer = "first" }
                } );

                Assert.ThrowsAsync<InvalidOperationException>( () => repository.SaveAnswersAsync( crossId, new[]
                {
                    new CrossAnswer { CrossId = crossId, CrossQuestionId = questionId, UserId = secondUserId, Answer = "second" }
                } ) );

                var answers = await database.Context.CrossAnswers.AsNoTracking().Where( a => a.CrossId == crossId ).ToListAsync();
                Assert.AreEqual( 1, answers.Count );
                Assert.AreEqual( firstUserId, answers.Single().UserId );
                Assert.AreEqual( "first", answers.Single().Answer );
            }
        }

        [Test]
        public async Task SaveDayAnswersAsync_LeavesTheOtherUsersDayAnswersInPlace()
        {
            using ( var database = new SqliteGuildDatabase() )
            {
                var repository = new CrossRepository( database.Context );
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

                await repository.SaveDayAnswersAsync( crossId, dayId, secondUserId, new[]
                {
                    new CrossDayAnswer
                    {
                        CrossId = crossId,
                        DayId = dayId,
                        QuestionId = questionId,
                        UserId = secondUserId,
                        Answer = "added"
                    }
                } );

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
                var repository = new CrossRepository( database.Context );
                var crossId = Guid.NewGuid();
                var userId = Guid.NewGuid();
                database.Context.Crosses.Add( new Cross { Id = crossId, Name = "Faith", Description = "A cross", Index = 1 } );
                await database.Context.SaveChangesAsync();

                var result = await repository.MarkCompleteAsync( crossId, userId );

                Assert.AreEqual( crossId, result.CrossId );
                Assert.AreEqual( userId, result.UserId );
                Assert.AreEqual( 100, result.PercentComplete );
                Assert.IsNull( result.DayId );
                Assert.IsTrue( result.CompletedAt <= DateTime.UtcNow );
                Assert.AreEqual( 1, await database.Context.CrossApprovals.CountAsync() );
            }
        }

        [Test]
        public async Task MarkDayCompleteAsync_WritesADayApproval()
        {
            using ( var database = new SqliteGuildDatabase() )
            {
                var repository = new CrossRepository( database.Context );
                var crossId = Guid.NewGuid();
                var dayId = Guid.NewGuid();
                var userId = Guid.NewGuid();
                database.Context.Crosses.Add( new Cross { Id = crossId, Name = "Faith", Description = "A cross", Index = 1 } );
                database.Context.CrossDays.Add( new CrossDay { DayId = dayId, CrossId = crossId, Passage = "John 1", Weight = 10, Index = 0, IsCheckpoint = true } );
                await database.Context.SaveChangesAsync();

                var result = await repository.MarkDayCompleteAsync( crossId, userId, dayId );

                Assert.AreEqual( crossId, result.CrossId );
                Assert.AreEqual( userId, result.UserId );
                Assert.AreEqual( dayId, result.DayId );
                Assert.IsTrue( result.CompletedAt <= DateTime.UtcNow );
                Assert.AreEqual( 1, await database.Context.CrossApprovals.CountAsync() );
            }
        }
    }
}
