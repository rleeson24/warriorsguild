using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Data.Models.Rings;
using WarriorsGuild.Data.Models.Rings.Status;
using WarriorsGuild.DataAccess;
using WarriorsGuild.Email;
using WarriorsGuild.Providers;
using WarriorsGuild.Rings;
using WarriorsGuild.Rings.Mappers;
using WarriorsGuild.Storage;
using static WarriorsGuild.Tests.TestHelpers;

namespace WarriorsGuild.Tests.Rings
{
    [TestFixture]
    public class RingRepositoryTests
    {
        [Test]
        public async Task GetPinnedRings_WhenWeightsSumToZero_ReturnsZeroPercent()
        {
            using ( var database = new SqliteGuildDatabase() )
            {
                var provider = CreateProvider( database );
                var userId = Guid.NewGuid();
                var ring = new Ring { Name = "Faith", Description = "A ring", Index = 1 };
                ring.Requirements.Add( new RingRequirement { ActionToComplete = "None", Index = 0, Weight = 0 } );
                database.Context.PinnedRings.Add( new PinnedRing { UserId = userId, Ring = ring } );
                database.Context.SaveChanges();

                var result = await provider.GetPinnedRings( userId, CancellationToken.None );

                Assert.AreEqual( 0, result.Single().PercentComplete );
            }
        }

        [Test]
        public async Task GetPinnedRings_ReturnsThePercentOfCompletedWeight()
        {
            using ( var database = new SqliteGuildDatabase() )
            {
                var provider = CreateProvider( database );
                var userId = Guid.NewGuid();
                var ring = new Ring { Name = "Faith", Description = "A ring", Index = 1 };
                var completed = new RingRequirement { ActionToComplete = "First", Index = 0, Weight = 40 };
                var open = new RingRequirement { ActionToComplete = "Second", Index = 1, Weight = 60 };
                ring.Requirements.Add( completed );
                ring.Requirements.Add( open );
                database.Context.Rings.Add( ring );
                await database.Context.SaveChangesAsync();
                database.Context.PinnedRings.Add( new PinnedRing { UserId = userId, RingId = ring.Id, Ring = ring } );
                database.Context.RingStatuses.Add( new RingStatus
                {
                    RingId = ring.Id,
                    RingRequirementId = completed.Id,
                    UserId = userId,
                    WarriorCompleted = DateTime.UtcNow
                } );
                await database.Context.SaveChangesAsync();

                var result = await provider.GetPinnedRings( userId, CancellationToken.None );

                Assert.AreEqual( 40, result.Single().PercentComplete );
            }
        }

        [Test]
        public async Task GetPinnedRings_KeepsIncompleteAndUnsubmittedPinsAndDropsSubmittedHundredPercentPins()
        {
            using ( var database = new SqliteGuildDatabase() )
            {
                var provider = CreateProvider( database );
                var userId = Guid.NewGuid();
                var incomplete = CreatePinnedRing( database, userId, "Incomplete", 100, completeRequirement: false, approval: null );
                var unsubmitted = CreatePinnedRing( database, userId, "Unsubmitted", 100, completeRequirement: true, approval: null );
                var submitted = CreatePinnedRing( database, userId, "Submitted", 100, completeRequirement: true, approval: new RingApproval
                {
                    UserId = userId,
                    CompletedAt = DateTime.UtcNow
                } );
                await database.Context.SaveChangesAsync();

                var result = (await provider.GetPinnedRings( userId, CancellationToken.None )).ToArray();

                Assert.AreEqual( 2, result.Length );
                Assert.AreEqual( 0, result.Single( r => r.RingId == incomplete.Id ).PercentComplete );
                Assert.AreEqual( 100, result.Single( r => r.RingId == unsubmitted.Id ).PercentComplete );
                Assert.IsFalse( result.Any( r => r.RingId == submitted.Id ) );
            }
        }

        private Ring CreatePinnedRing( SqliteGuildDatabase database, Guid userId, string name, int weight, bool completeRequirement, RingApproval approval )
        {
            var ring = new Ring { Name = name, Description = "A ring", Index = 1 };
            var requirement = new RingRequirement { ActionToComplete = name, Index = 0, Weight = weight };
            ring.Requirements.Add( requirement );
            database.Context.Rings.Add( ring );
            database.Context.SaveChanges();
            database.Context.PinnedRings.Add( new PinnedRing { UserId = userId, RingId = ring.Id, Ring = ring } );
            if ( completeRequirement )
            {
                database.Context.RingStatuses.Add( new RingStatus
                {
                    RingId = ring.Id,
                    RingRequirementId = requirement.Id,
                    UserId = userId,
                    WarriorCompleted = DateTime.UtcNow
                } );
            }
            if ( approval != null )
            {
                approval.RingId = ring.Id;
                database.Context.RingApprovals.Add( approval );
            }
            return ring;
        }

        private RingsProvider CreateProvider( SqliteGuildDatabase database )
        {
            return new RingsProvider(
                new RingRepository( database.Context ),
                new ProofOfCompletionRepository( database.Context ),
                new AccountRepository( database.Context ),
                CreateQueryExecutor(),
                new UnitOfWork( database.Context ),
                new Mock<IRingMapper>( MockBehavior.Loose ).Object,
                new TestDateTimeProvider(),
                new Mock<IUserProvider>( MockBehavior.Loose ).Object,
                new Mock<IBlobProvider>( MockBehavior.Loose ).Object,
                new Mock<IEmailProvider>( MockBehavior.Loose ).Object,
                new Mock<IHttpContextAccessor>( MockBehavior.Loose ).Object,
                new Mock<ILogger<RingsProvider>>( MockBehavior.Loose ).Object );
        }
    }
}
