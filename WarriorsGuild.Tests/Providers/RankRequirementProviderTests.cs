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
using WarriorsGuild.Ranks;
using WarriorsGuild.Ranks.Mappers;
using WarriorsGuild.Ranks.ViewModels;
using static WarriorsGuild.Tests.TestHelpers;

namespace WarriorsGuild.Tests.Providers
{
    [TestFixture]
    public class RankRequirementProviderTests
    {
        protected Fixture _fixture = new Fixture();
        private MockRepository mockRepository;

        private Guid USERID = Guid.NewGuid();

        private Mock<IUnitOfWork> mockUnitOfWork;
        private Mock<IRankRepository> mockRankRepository;
        private Mock<IRankMapper> mockRankMapper;
        private Mock<IRankStatusProvider> mockRankStatusProvider;
        private Mock<IProofOfCompletionRepository> mockProofRepository;

        [SetUp]
        public void SetUp()
        {
            this.mockRepository = new MockRepository( MockBehavior.Strict );

            this.mockUnitOfWork = this.mockRepository.Create<IUnitOfWork>();
            this.mockRankRepository = this.mockRepository.Create<IRankRepository>();
            this.mockRankMapper = this.mockRepository.Create<IRankMapper>();
            this.mockRankStatusProvider = this.mockRepository.Create<IRankStatusProvider>();
            this.mockProofRepository = this.mockRepository.Create<IProofOfCompletionRepository>();
        }

        [TearDown]
        public void TearDown()
        {
            this.mockRepository.VerifyAll();
        }

        private RankRequirementProvider CreateProvider()
        {
            return new RankRequirementProvider(
                this.mockUnitOfWork.Object,
                this.mockRankRepository.Object,
                this.mockProofRepository.Object,
                CreateQueryExecutor(),
                this.mockRankMapper.Object,
                mockRankStatusProvider.Object );
        }

        [Test]
        public async Task GetRequirementsAsync_WithoutRingCrossOrAttachment_MapsTheStatus()
        {
            Guid userIdForStatuses = USERID;
            var unitUnderTest = this.CreateProvider();
            var id = Guid.NewGuid();
            var requirement = _fixture.Build<RankRequirement>()
                .With( r => r.RankId, id )
                .With( r => r.RequireRing, false )
                .With( r => r.RequireCross, false )
                .With( r => r.RequireAttachment, false )
                .Create();
            var status = _fixture.Build<RankStatus>().With( s => s.RankRequirementId, requirement.Id ).With( s => s.UserId, userIdForStatuses ).Create();
            var viewModel = _fixture.Create<RankRequirementViewModel>();
            mockRankRepository.Setup( m => m.RankRequirements ).Returns( CreateAsyncQueryable( new[] { requirement } ) );
            mockRankStatusProvider.Setup( m => m.GetStatusesAsync( id, userIdForStatuses, It.IsAny<CancellationToken>() ) ).ReturnsAsync( new[] { status } );
            mockRankMapper.Setup( m => m.CreateRequirementViewModel( requirement, status.WarriorCompleted, status.GuardianCompleted, It.IsAny<IEnumerable<MinimalRingDetail>>(), It.IsAny<IEnumerable<MinimalCrossDetail>>(), It.IsAny<IEnumerable<MinimalGoalDetail>>() ) ).Returns( viewModel );

            var result = await unitUnderTest.GetRequirementsWithStatus( id, userIdForStatuses, CancellationToken.None );

            Assert.IsTrue( new[] { viewModel }.SequenceEqual( result ) );
        }

        [Test]
        public async Task GetRequirementsAsync_WithRingCrossAndAttachment_LoadsRelatedDetails()
        {
            Guid userIdForStatuses = USERID;
            var unitUnderTest = this.CreateProvider();
            var id = Guid.NewGuid();
            var requirement = _fixture.Build<RankRequirement>()
                .With( r => r.RankId, id )
                .With( r => r.RequireRing, true )
                .With( r => r.RequireCross, true )
                .With( r => r.RequireAttachment, true )
                .Create();
            var status = _fixture.Build<RankStatus>().With( s => s.RankRequirementId, requirement.Id ).With( s => s.UserId, userIdForStatuses ).Create();
            var rings = _fixture.CreateMany<MinimalRingDetail>( 1 ).ToArray();
            var crosses = _fixture.CreateMany<MinimalCrossDetail>( 1 ).ToArray();
            var attachments = new[] { new MinimalAttachmentDetail { Id = Guid.NewGuid() } };
            var viewModel = _fixture.Create<RankRequirementViewModel>();
            var rankCross = new RankRequirementCross
            {
                RankId = requirement.RankId,
                RankRequirementId = requirement.Id,
                CrossId = crosses[ 0 ].Id,
                Cross = new WarriorsGuild.Data.Models.Crosses.Cross { Id = crosses[ 0 ].Id, Name = crosses[ 0 ].Name, ImageUploaded = crosses[ 0 ].ImageUploaded, ImageExtension = crosses[ 0 ].ImageExtension }
            };
            var completedRing = new WarriorsGuild.DataAccess.Models.RankStatusCompletedRing
            {
                RankId = requirement.RankId,
                RankRequirementId = requirement.Id,
                UserId = userIdForStatuses,
                RingId = rings[ 0 ].Id,
                Ring = new WarriorsGuild.Data.Models.Rings.Ring { Id = rings[ 0 ].Id, Name = rings[ 0 ].Name, ImageUploaded = rings[ 0 ].ImageUploaded, ImageExtension = rings[ 0 ].ImageExtension }
            };
            mockRankRepository.Setup( m => m.RankRequirements ).Returns( CreateAsyncQueryable( new[] { requirement } ) );
            mockRankRepository.Setup( m => m.RankCrossesWithCross ).Returns( CreateAsyncQueryable( new[] { rankCross } ) );
            mockRankRepository.Setup( m => m.RankStatusRingsWithRing ).Returns( CreateAsyncQueryable( new[] { completedRing } ) );
            mockProofRepository.Setup( m => m.Attachments ).Returns( CreateAsyncQueryable( new[]
            {
                new WarriorsGuild.DataAccess.Models.ProofOfCompletionAttachment { Id = attachments[ 0 ].Id, RequirementId = requirement.Id, UserId = userIdForStatuses, StorageKey = "proof", FileExtension = ".pdf" }
            } ) );
            mockRankStatusProvider.Setup( m => m.GetStatusesAsync( id, userIdForStatuses, It.IsAny<CancellationToken>() ) ).ReturnsAsync( new[] { status } );
            mockRankMapper.Setup( m => m.CreateRequirementViewModel( requirement, status.WarriorCompleted, status.GuardianCompleted, It.IsAny<IEnumerable<MinimalRingDetail>>(), It.IsAny<IEnumerable<MinimalCrossDetail>>(), It.IsAny<IEnumerable<MinimalGoalDetail>>() ) ).Returns( viewModel );

            var result = await unitUnderTest.GetRequirementsWithStatus( id, userIdForStatuses, CancellationToken.None );

            Assert.IsTrue( new[] { viewModel }.SequenceEqual( result ) );
        }

        [Test]
        public async Task UpdateRequirementsAsync()
        {
            var unitUnderTest = this.CreateProvider();
            var id = Guid.NewGuid();
            var existingRequirementsList = _fixture.Build<RankRequirement>().With( r => r.RankId, id ).CreateMany( 4 ).ToList();
            var requirements = existingRequirementsList.Take( 3 ).Select( r => new RankRequirementViewModel
            {
                Id = r.Id,
                RankId = r.RankId,
                RequireRing = r.RequireRing,
                RequireCross = r.RequireCross,
                RequireAttachment = r.RequireAttachment,
                RequiredRingType = r.RequiredRingType,
                RequiredRingCount = r.RequiredRingCount,
                RequiredCrossCount = r.RequiredCrossCount,
                Weight = r.Weight,
                Index = r.Index,
                ActionToComplete = r.ActionToComplete,
                SeeHowLink = r.SeeHowLink,
                Optional = r.Optional,
                InitiatedByGuardian = r.InitiatedByGuardian,
                ShowAtPercent = r.ShowAtPercent,
                CrossesToComplete = Array.Empty<MinimalCrossDetail>()
            } );
            mockRankRepository.Setup( m => m.RankRequirements ).Returns( CreateAsyncQueryable( existingRequirementsList ) );
            mockRankRepository.Setup( m => m.RankCrosses ).Returns( CreateAsyncQueryable( Array.Empty<RankRequirementCross>() ) );
            mockRankRepository.Setup( m => m.Remove( existingRequirementsList[ 3 ] ) );
            foreach ( var existing in existingRequirementsList.Take( 3 ) )
            {
                mockRankRepository.Setup( m => m.Update( existing ) );
            }
            mockUnitOfWork.Setup( m => m.SaveChangesAsync( It.IsAny<CancellationToken>() ) ).ReturnsAsync( 1 );

            await unitUnderTest.UpdateRequirementsAsync( id, requirements, CancellationToken.None );
        }
    }
}
