using AutoFixture;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Data.Models.Ranks;
using WarriorsGuild.Data.Models.Ranks.Status;
using WarriorsGuild.DataAccess;
using WarriorsGuild.DataAccess.Models;
using WarriorsGuild.Email;
using WarriorsGuild.Helpers.Utilities;
using WarriorsGuild.Models;
using WarriorsGuild.Providers;
using WarriorsGuild.Ranks;
using WarriorsGuild.Ranks.Mappers;
using WarriorsGuild.Ranks.Models;
using WarriorsGuild.Ranks.Models.Status;
using WarriorsGuild.Ranks.ViewModels;
using WarriorsGuild.Storage;
using WarriorsGuild.Storage.Models;
using static WarriorsGuild.Tests.TestHelpers;
using System.Threading;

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

        [SetUp]
        public void SetUp()
        {
            this.mockRepository = new MockRepository( MockBehavior.Strict );

            this.mockUnitOfWork = this.mockRepository.Create<IUnitOfWork>();
            this.mockRankRepository = this.mockRepository.Create<IRankRepository>();
            this.mockRankMapper = this.mockRepository.Create<IRankMapper>();
            this.mockRankStatusProvider = this.mockRepository.Create<IRankStatusProvider>();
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
                this.mockRankMapper.Object,
                mockRankStatusProvider.Object);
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
            mockRankRepository.Setup( m => m.GetRequirements( id ) ).Returns( CreateAsyncQueryable( new[] { requirement } ) );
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
            mockRankRepository.Setup( m => m.GetRequirements( id ) ).Returns( CreateAsyncQueryable( new[] { requirement } ) );
            mockRankStatusProvider.Setup( m => m.GetStatusesAsync( id, userIdForStatuses, It.IsAny<CancellationToken>() ) ).ReturnsAsync( new[] { status } );
            mockRankStatusProvider.Setup( m => m.GetRingsForRankStatus( requirement.RankId, requirement.Id, userIdForStatuses, It.IsAny<CancellationToken>() ) ).ReturnsAsync( rings );
            mockRankRepository.Setup( m => m.CrossesForRankReq( requirement.RankId, requirement.Id, It.IsAny<CancellationToken>() ) ).ReturnsAsync( crosses );
            mockRankStatusProvider.Setup( m => m.GetAttachmentsForRankStatus( requirement.Id, userIdForStatuses, It.IsAny<CancellationToken>() ) ).ReturnsAsync( attachments );
            mockRankMapper.Setup( m => m.CreateRequirementViewModel( requirement, status.WarriorCompleted, status.GuardianCompleted, rings, crosses, attachments ) ).Returns( viewModel );

            var result = await unitUnderTest.GetRequirementsWithStatus( id, userIdForStatuses, CancellationToken.None );

            Assert.IsTrue( new[] { viewModel }.SequenceEqual( result ) );
        }

        [Test]
        public async Task UpdateRequirementsAsync()
        {
            var unitUnderTest = this.CreateProvider();
            var id = Guid.NewGuid();
            var existingRequirementsList = _fixture.Build<RankRequirement>().With( r => r.RankId, id ).CreateMany( 4 ).ToList();
            var requirements = _fixture.Build<RankRequirementViewModel>().CreateMany( 3 );
            mockRankRepository.Setup( m => m.GetRequirements( id ) ).Returns( CreateAsyncQueryable( existingRequirementsList ) );
            mockRankRepository.Setup( m => m.UpdateRequirementsAsync( id, It.IsAny<IEnumerable<RankRequirementViewModel>>(), It.IsAny<IEnumerable<RankRequirement>>(), It.IsAny<CancellationToken>() ) ).Returns( Task.CompletedTask );
            mockUnitOfWork.Setup( m => m.SaveChangesAsync(It.IsAny<CancellationToken>()) ).ReturnsAsync( 1 );

            await unitUnderTest.UpdateRequirementsAsync( id, requirements, CancellationToken.None );
        }
    }
}
