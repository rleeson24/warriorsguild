using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Data.Models.Crosses;
using WarriorsGuild.Data.Models.Ranks;
using WarriorsGuild.Data.Models.Ranks.Status;
using WarriorsGuild.Data.Models.Rings;
using WarriorsGuild.Data.Models.Rings.Status;
using WarriorsGuild.DataAccess;
using WarriorsGuild.DataAccess.Models;
using WarriorsGuild.Ranks;
using WarriorsGuild.Ranks.Mappers;
using WarriorsGuild.Ranks.Models.Status;
using WarriorsGuild.Storage;
using Moq;
using static WarriorsGuild.Tests.TestHelpers;

namespace WarriorsGuild.Tests.Ranks
{
    [TestFixture]
    public class RankRepositoryTests
    {
        [Test]
        public async Task AllAssociatedRingsAndCrossesAreCompletedAndApprovedAsync_RequiresThisUsersApproval()
        {
            using ( var database = new SqliteGuildDatabase() )
            {
                var helpers = new RanksProviderHelpers( new RankRepository( database.Context ), CreateQueryExecutor() );
                var warriorId = Guid.NewGuid();
                var otherUserId = Guid.NewGuid();
                var rank = new Rank { Name = "Squire", Description = "A rank", Index = 1 };
                var ring = new Ring { Name = "Faith", Description = "A ring", Index = 1 };
                database.Context.Ranks.Add( rank );
                database.Context.Rings.Add( ring );
                await database.Context.SaveChangesAsync();
                var requirement = new RankRequirement
                {
                    RankId = rank.Id,
                    ActionToComplete = "Complete a ring",
                    Index = 0,
                    Weight = 100,
                    RequireRing = true,
                    RequiredRingCount = 1
                };
                database.Context.RankRequirements.Add( requirement );
                await database.Context.SaveChangesAsync();
                var completedRing = new RankStatusCompletedRing
                {
                    Key = 1,
                    RankId = rank.Id,
                    RankRequirementId = requirement.Id,
                    UserId = warriorId,
                    RingId = ring.Id
                };
                database.Context.RankStatusRings.Add( completedRing );
                database.Context.Entry( completedRing ).Property( r => r.Key ).IsTemporary = false;
                database.Context.RingApprovals.Add( new RingApproval
                {
                    UserId = otherUserId,
                    RingId = ring.Id,
                    CompletedAt = DateTime.UtcNow,
                    ApprovedAt = DateTime.UtcNow
                } );
                await database.Context.SaveChangesAsync();

                var result = await helpers.AllAssociatedRingsAndCrossesAreCompletedAndApprovedAsync( rank.Id, new[] { requirement.Id }, warriorId, CancellationToken.None );

                Assert.IsFalse( result );

                database.Context.RingApprovals.Add( new RingApproval
                {
                    UserId = warriorId,
                    RingId = ring.Id,
                    CompletedAt = DateTime.UtcNow,
                    ApprovedAt = DateTime.UtcNow
                } );
                await database.Context.SaveChangesAsync();

                result = await helpers.AllAssociatedRingsAndCrossesAreCompletedAndApprovedAsync( rank.Id, new[] { requirement.Id }, warriorId, CancellationToken.None );

                Assert.IsTrue( result );
            }
        }

        [Test]
        public async Task AllAssociatedRingsAndCrossesAreCompletedAndApprovedAsync_NullRequiredRingCount_ReturnsFalse()
        {
            using ( var database = new SqliteGuildDatabase() )
            {
                var helpers = new RanksProviderHelpers( new RankRepository( database.Context ), CreateQueryExecutor() );
                var rank = new Rank { Name = "Squire", Description = "A rank", Index = 1 };
                database.Context.Ranks.Add( rank );
                database.Context.SaveChanges();
                var requirement = new RankRequirement
                {
                    RankId = rank.Id,
                    ActionToComplete = "Complete a ring",
                    Index = 0,
                    Weight = 100,
                    RequireRing = true,
                    RequiredRingCount = null
                };
                database.Context.RankRequirements.Add( requirement );
                database.Context.SaveChanges();

                var result = await helpers.AllAssociatedRingsAndCrossesAreCompletedAndApprovedAsync( rank.Id, new[] { requirement.Id }, Guid.NewGuid(), CancellationToken.None );

                Assert.IsFalse( result );
            }
        }

        [Test]
        public async Task AllPreviousRanksCompleteAsync_IsTrueOnlyWhenEveryLowerRankIsFullyApprovedForThisUser()
        {
            using ( var database = new SqliteGuildDatabase() )
            {
                var helpers = new RanksProviderHelpers( new RankRepository( database.Context ), CreateQueryExecutor() );
                var userId = Guid.NewGuid();
                var otherUserId = Guid.NewGuid();
                var earlier = new Rank { Name = "Earlier", Description = "A rank", Index = 1 };
                var current = new Rank { Name = "Current", Description = "A rank", Index = 2 };
                database.Context.Ranks.AddRange( earlier, current );
                await database.Context.SaveChangesAsync();

                Assert.IsFalse( await helpers.AllPreviousRanksComplete( current.Id, userId, CancellationToken.None ) );

                database.Context.RankApprovals.Add( new RankApproval
                {
                    UserId = otherUserId,
                    RankId = earlier.Id,
                    PercentComplete = 100,
                    CompletedAt = DateTime.UtcNow,
                    ApprovedAt = DateTime.UtcNow
                } );
                await database.Context.SaveChangesAsync();
                Assert.IsFalse( await helpers.AllPreviousRanksComplete( current.Id, userId, CancellationToken.None ) );

                database.Context.RankApprovals.Add( new RankApproval
                {
                    UserId = userId,
                    RankId = earlier.Id,
                    PercentComplete = 50,
                    CompletedAt = DateTime.UtcNow,
                    ApprovedAt = DateTime.UtcNow
                } );
                await database.Context.SaveChangesAsync();
                Assert.IsFalse( await helpers.AllPreviousRanksComplete( current.Id, userId, CancellationToken.None ) );

                database.Context.RankApprovals.Add( new RankApproval
                {
                    UserId = userId,
                    RankId = earlier.Id,
                    PercentComplete = 100,
                    CompletedAt = DateTime.UtcNow,
                    ApprovedAt = DateTime.UtcNow
                } );
                await database.Context.SaveChangesAsync();
                Assert.IsTrue( await helpers.AllPreviousRanksComplete( current.Id, userId, CancellationToken.None ) );
            }
        }

        [Test]
        public async Task GetTotalCompletedPercentAsync_SumsLiveStatusesForThisUser()
        {
            using ( var database = new SqliteGuildDatabase() )
            {
                var helpers = new RanksProviderHelpers( new RankRepository( database.Context ), CreateQueryExecutor() );
                var userId = Guid.NewGuid();
                var otherUserId = Guid.NewGuid();
                var rank = new Rank { Name = "Squire", Description = "A rank", Index = 1 };
                database.Context.Ranks.Add( rank );
                await database.Context.SaveChangesAsync();
                var completed = new RankRequirement { RankId = rank.Id, ActionToComplete = "First", Index = 0, Weight = 40 };
                var returned = new RankRequirement { RankId = rank.Id, ActionToComplete = "Second", Index = 1, Weight = 60 };
                database.Context.RankRequirements.AddRange( completed, returned );
                await database.Context.SaveChangesAsync();
                database.Context.RankStatuses.AddRange(
                    new RankStatus { RankId = rank.Id, RankRequirementId = completed.Id, UserId = userId, WarriorCompleted = DateTime.UtcNow },
                    new RankStatus { RankId = rank.Id, RankRequirementId = returned.Id, UserId = userId, WarriorCompleted = DateTime.UtcNow, ReturnedTs = DateTime.UtcNow },
                    new RankStatus { RankId = rank.Id, RankRequirementId = returned.Id, UserId = otherUserId, WarriorCompleted = DateTime.UtcNow } );
                await database.Context.SaveChangesAsync();

                var result = await helpers.GetTotalCompletedPercent( rank.Id, userId, CancellationToken.None );

                Assert.AreEqual( 40, result );
            }
        }

        [Test]
        public async Task DeleteRankStatusWithRelatedAsync_RefusesAGuardianApprovedRow()
        {
            using ( var database = new SqliteGuildDatabase() )
            {
                var provider = CreateStatusProvider( database );
                var userId = Guid.NewGuid();
                var rank = new Rank { Name = "Squire", Description = "A rank", Index = 1 };
                database.Context.Ranks.Add( rank );
                await database.Context.SaveChangesAsync();
                var requirement = new RankRequirement { RankId = rank.Id, ActionToComplete = "First", Index = 0, Weight = 100 };
                database.Context.RankRequirements.Add( requirement );
                await database.Context.SaveChangesAsync();
                database.Context.RankStatuses.Add( new RankStatus
                {
                    RankId = rank.Id,
                    RankRequirementId = requirement.Id,
                    UserId = userId,
                    WarriorCompleted = DateTime.UtcNow,
                    GuardianCompleted = DateTime.UtcNow
                } );
                await database.Context.SaveChangesAsync();

                var result = await provider.DeleteRankStatusAsync( new RankStatusUpdateModel { RankId = rank.Id, RankRequirementId = requirement.Id }, userId, CancellationToken.None );

                Assert.IsFalse( result.Success );
                Assert.AreEqual( "This requirement completion cannot be undone because it has already been approved", result.Error );
                var status = await database.Context.RankStatuses.SingleAsync();
                Assert.IsNull( status.RecalledByWarriorTs );
            }
        }

        [Test]
        public async Task DeleteRankStatusWithRelatedAsync_RecallsTheStatusAndRemovesRelatedRows()
        {
            using ( var database = new SqliteGuildDatabase() )
            {
                var provider = CreateStatusProvider( database );
                var userId = Guid.NewGuid();
                var rank = new Rank { Name = "Squire", Description = "A rank", Index = 1 };
                var ring = new Ring { Name = "Faith", Description = "A ring", Index = 1 };
                var cross = new Cross { Name = "Hope", Description = "A cross", Index = 1 };
                database.Context.Ranks.Add( rank );
                database.Context.Rings.Add( ring );
                database.Context.Crosses.Add( cross );
                await database.Context.SaveChangesAsync();
                var requirement = new RankRequirement { RankId = rank.Id, ActionToComplete = "First", Index = 0, Weight = 100 };
                database.Context.RankRequirements.Add( requirement );
                await database.Context.SaveChangesAsync();
                database.Context.RankStatuses.Add( new RankStatus
                {
                    RankId = rank.Id,
                    RankRequirementId = requirement.Id,
                    UserId = userId,
                    WarriorCompleted = DateTime.UtcNow
                } );
                var completedRing = new RankStatusCompletedRing
                {
                    Key = 1,
                    RankId = rank.Id,
                    RankRequirementId = requirement.Id,
                    UserId = userId,
                    RingId = ring.Id
                };
                var completedCross = new RankStatusCompletedCross
                {
                    Key = 1,
                    RankId = rank.Id,
                    RankRequirementId = requirement.Id,
                    UserId = userId,
                    CrossId = cross.Id
                };
                database.Context.RankStatusRings.Add( completedRing );
                database.Context.RankStatusCrosses.Add( completedCross );
                database.Context.Entry( completedRing ).Property( r => r.Key ).IsTemporary = false;
                database.Context.Entry( completedCross ).Property( c => c.Key ).IsTemporary = false;
                database.Context.ProofOfCompletionAttachments.Add( new ProofOfCompletionAttachment
                {
                    RequirementId = requirement.Id,
                    UserId = userId,
                    StorageKey = "proof",
                    FileExtension = ".pdf"
                } );
                await database.Context.SaveChangesAsync();

                var result = await provider.DeleteRankStatusAsync( new RankStatusUpdateModel { RankId = rank.Id, RankRequirementId = requirement.Id }, userId, CancellationToken.None );

                Assert.IsTrue( result.Success );
                var status = await database.Context.RankStatuses.SingleAsync();
                Assert.IsNotNull( status.RecalledByWarriorTs );
                Assert.AreEqual( 0, await database.Context.RankStatusRings.CountAsync() );
                Assert.AreEqual( 0, await database.Context.RankStatusCrosses.CountAsync() );
                Assert.AreEqual( 0, await database.Context.ProofOfCompletionAttachments.CountAsync() );
            }
        }

        private RankStatusProvider CreateStatusProvider( SqliteGuildDatabase database )
        {
            return new RankStatusProvider(
                new UnitOfWork( database.Context ),
                new RankRepository( database.Context ),
                new ProofOfCompletionRepository( database.Context ),
                CreateQueryExecutor(),
                new RankMapper(),
                new TestDateTimeProvider(),
                new RanksProviderHelpers( new RankRepository( database.Context ), CreateQueryExecutor() ),
                new Mock<IBlobProvider>( MockBehavior.Loose ).Object );
        }
    }
}
