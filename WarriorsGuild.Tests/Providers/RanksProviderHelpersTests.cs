using AutoFixture;
using Moq;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Data.Models.Ranks;
using WarriorsGuild.Data.Models.Ranks.Status;
using WarriorsGuild.DataAccess;
using WarriorsGuild.DataAccess.Models;
using WarriorsGuild.Ranks;
using static WarriorsGuild.Tests.TestHelpers;

namespace WarriorsGuild.Tests.Providers
{
    [TestFixture]
    public class RanksProviderHelpersTests
    {
        protected Fixture _fixture = new Fixture();
        private MockRepository mockRepository;

        private Mock<IRankRepository> mockRankRepository;
        private Guid userId = Guid.NewGuid();
        protected Guid userIdForStatuses = Guid.NewGuid();

        [SetUp]
        public void SetUp()
        {
            this.mockRepository = new MockRepository( MockBehavior.Strict );

            this.mockRankRepository = this.mockRepository.Create<IRankRepository>();
        }

        [TearDown]
        public void TearDown()
        {
            this.mockRepository.VerifyAll();
        }

        private RanksProviderHelpers CreateRanksProviderHelpers()
        {
            return new RanksProviderHelpers(
                this.mockRankRepository.Object,
                CreateQueryExecutor() );
        }

        [Test]
        [TestCase( 0 )]
        [TestCase( 1 )]
        [TestCase( 2 )]
        [TestCase( 3 )]
        [TestCase( 4 )]
        public async Task GetTotalCompletedPercent_StateUnderTest_ExpectedBehavior( Int32 requirementsCompleted )
        {
            var ranksProviderHelpers = this.CreateRanksProviderHelpers();
            var rankId = Guid.NewGuid();
            var requirements = Enumerable.Range( 0, 4 ).Select( i => _fixture.Build<RankRequirement>().With( r => r.RankId, rankId ).With( r => r.Weight, 10 ).Create() ).ToArray();
            var statuses = requirements.Take( requirementsCompleted ).Select( r => _fixture.Build<RankStatus>()
                .With( s => s.RankId, rankId )
                .With( s => s.RankRequirementId, r.Id )
                .With( s => s.UserId, userIdForStatuses )
                .With( s => s.RecalledByWarriorTs, (DateTime?)null )
                .With( s => s.ReturnedTs, (DateTime?)null )
                .Create() ).ToArray();
            mockRankRepository.Setup( m => m.RankRequirements ).Returns( CreateAsyncQueryable( requirements ) );
            mockRankRepository.Setup( m => m.RankStatuses ).Returns( CreateAsyncQueryable( statuses ) );

            var result = await ranksProviderHelpers.GetTotalCompletedPercent( rankId, userIdForStatuses, CancellationToken.None );

            Assert.AreEqual( requirementsCompleted * 10, result );
        }

        [Test]
        public async Task AllAssociatedRingsAndCrossesAreCompletedAndApprovedAsync_AllRingsCrossesAreApproved_ReturnsTrue()
        {
            var ranksProviderHelpers = this.CreateRanksProviderHelpers();
            var rankId = Guid.NewGuid();
            var requirement = _fixture.Build<RankRequirement>()
                .With( r => r.RankId, rankId )
                .With( r => r.RequireRing, true )
                .With( r => r.RequiredRingCount, 1 )
                .With( r => r.RequireCross, false )
                .Create();
            var ringId = Guid.NewGuid();
            var completedRing = new RankStatusCompletedRing { RankId = rankId, RankRequirementId = requirement.Id, UserId = userIdForStatuses, RingId = ringId };
            var approval = new WarriorsGuild.Data.Models.Rings.Status.RingApproval { RingId = ringId, UserId = userIdForStatuses, ApprovedAt = DateTime.UtcNow };
            mockRankRepository.Setup( m => m.RankRequirements ).Returns( CreateAsyncQueryable( new[] { requirement } ) );
            mockRankRepository.Setup( m => m.RankStatusRings ).Returns( CreateAsyncQueryable( new[] { completedRing } ) );
            mockRankRepository.Setup( m => m.RingApprovals ).Returns( CreateAsyncQueryable( new[] { approval } ) );

            var result = await ranksProviderHelpers.AllAssociatedRingsAndCrossesAreCompletedAndApprovedAsync( rankId, new[] { requirement.Id }, userIdForStatuses, CancellationToken.None );

            Assert.IsTrue( result );
        }

        [Test]
        public async Task AllAssociatedRingsAndCrossesAreCompletedAndApprovedAsync_NotAllRingsCrossesAreApproved_ReturnsFalse()
        {
            var ranksProviderHelpers = this.CreateRanksProviderHelpers();
            var rankId = Guid.NewGuid();
            var requirement = _fixture.Build<RankRequirement>()
                .With( r => r.RankId, rankId )
                .With( r => r.RequireRing, true )
                .With( r => r.RequiredRingCount, 1 )
                .With( r => r.RequireCross, false )
                .Create();
            var ringId = Guid.NewGuid();
            var completedRing = new RankStatusCompletedRing { RankId = rankId, RankRequirementId = requirement.Id, UserId = userIdForStatuses, RingId = ringId };
            mockRankRepository.Setup( m => m.RankRequirements ).Returns( CreateAsyncQueryable( new[] { requirement } ) );
            mockRankRepository.Setup( m => m.RankStatusRings ).Returns( CreateAsyncQueryable( new[] { completedRing } ) );
            mockRankRepository.Setup( m => m.RingApprovals ).Returns( CreateAsyncQueryable( Array.Empty<WarriorsGuild.Data.Models.Rings.Status.RingApproval>() ) );

            var result = await ranksProviderHelpers.AllAssociatedRingsAndCrossesAreCompletedAndApprovedAsync( rankId, new[] { requirement.Id }, userIdForStatuses, CancellationToken.None );

            Assert.IsFalse( result );
        }

        [Test]
        public async Task AllPreviousRanksCompleteAsync_NotAllPreviousRanksAreApproved_ReturnsFalse()
        {
            var ranksProviderHelpers = this.CreateRanksProviderHelpers();
            var ranks = _fixture.CreateMany<Rank>( 8 ).ToList();
            for ( var i = 0; i < ranks.Count(); i++ ) ranks[ i ].Index = i;
            var rankId = ranks[ 2 ].Id;
            mockRankRepository.Setup( m => m.Ranks ).Returns( CreateAsyncQueryable( ranks ) );
            mockRankRepository.Setup( m => m.RankApprovals ).Returns( CreateAsyncQueryable( Array.Empty<RankApproval>() ) );

            var result = await ranksProviderHelpers.AllPreviousRanksComplete( rankId, userId, CancellationToken.None );

            Assert.IsFalse( result );
        }

        [Test]
        public async Task AllPreviousRanksComplete_AllPreviousRanksAreApproved_ReturnsTrue()
        {
            var ranksProviderHelpers = this.CreateRanksProviderHelpers();
            var ranks = _fixture.CreateMany<Rank>( 8 ).ToList();
            for ( var i = 0; i < ranks.Count(); i++ ) ranks[ i ].Index = i;
            var rankId = ranks[ 2 ].Id;
            var approvals = ranks.Take( 2 ).Select( r => new RankApproval
            {
                RankId = r.Id,
                UserId = userIdForStatuses,
                ApprovedAt = DateTime.UtcNow,
                PercentComplete = 100
            } ).ToArray();
            mockRankRepository.Setup( m => m.Ranks ).Returns( CreateAsyncQueryable( ranks ) );
            mockRankRepository.Setup( m => m.RankApprovals ).Returns( CreateAsyncQueryable( approvals ) );

            var result = await ranksProviderHelpers.AllPreviousRanksComplete( rankId, userIdForStatuses, CancellationToken.None );

            Assert.IsTrue( result );
        }
    }
}
