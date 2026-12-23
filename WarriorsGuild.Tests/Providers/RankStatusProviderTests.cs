using AutoFixture;
using Moq;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Data.Models.Ranks;
using WarriorsGuild.Data.Models.Ranks.Status;
using WarriorsGuild.DataAccess;
using WarriorsGuild.DataAccess.Models;
using WarriorsGuild.Helpers.Utilities;
using WarriorsGuild.Ranks;
using WarriorsGuild.Ranks.Mappers;
using WarriorsGuild.Ranks.Models.Status;
using WarriorsGuild.Storage;
using static WarriorsGuild.Tests.TestHelpers;

namespace WarriorsGuild.Tests.Providers
{
    [TestFixture]
    public class RankStatusProviderTests
    {
        protected Fixture _fixture = new Fixture();
        private MockRepository mockRepository;

        private Guid USERID = Guid.NewGuid();

        private Mock<IUnitOfWork> mockUnitOfWork;
        private Mock<IRankRepository> mockRankRepository;
        private Mock<IProofOfCompletionRepository> mockProofRepository;
        private Mock<IRankMapper> mockRankMapper;
        private Mock<IDateTimeProvider> mockDateTimeProvider;
        private Mock<IRanksProviderHelpers> mockRpHelpers;
        private Mock<IBlobProvider> mockAttachmentProvider;

        [SetUp]
        public void SetUp()
        {
            this.mockRepository = new MockRepository( MockBehavior.Strict );

            this.mockUnitOfWork = this.mockRepository.Create<IUnitOfWork>();
            this.mockRankRepository = this.mockRepository.Create<IRankRepository>();
            this.mockProofRepository = this.mockRepository.Create<IProofOfCompletionRepository>();
            this.mockRankMapper = this.mockRepository.Create<IRankMapper>();
            this.mockDateTimeProvider = this.mockRepository.Create<IDateTimeProvider>();
            this.mockAttachmentProvider = this.mockRepository.Create<IBlobProvider>();
            this.mockRpHelpers = this.mockRepository.Create<IRanksProviderHelpers>();
        }

        [TearDown]
        public void TearDown()
        {
            this.mockRepository.VerifyAll();
        }

        private RankStatusProvider CreateProvider()
        {
            return new RankStatusProvider(
                this.mockUnitOfWork.Object,
                this.mockRankRepository.Object,
                this.mockProofRepository.Object,
                CreateQueryExecutor(),
                this.mockRankMapper.Object,
                this.mockDateTimeProvider.Object,
                this.mockRpHelpers.Object,
                this.mockAttachmentProvider.Object );
        }

        [Test]
        public async Task RankStatuses()
        {
            var unitUnderTest = this.CreateProvider();
            var expectedRanks = new List<RankStatus>() { _fixture.Build<RankStatus>().Create() };
            mockRankRepository.Setup( m => m.RankStatuses ).Returns( CreateAsyncQueryable( expectedRanks ) );

            var result = await unitUnderTest.RankStatuses( CancellationToken.None );

            Assert.IsTrue( expectedRanks.SequenceEqual( result ) );
        }

        [Test]
        public async Task GetStatusesAsync()
        {
            var unitUnderTest = this.CreateProvider();
            var rankId = Guid.NewGuid();
            var userId = USERID;
            var expectedStatuses = _fixture.Build<RankStatus>().With( s => s.RankId, rankId ).With( s => s.UserId, userId ).With( s => s.RecalledByWarriorTs, (DateTime?)null ).With( s => s.ReturnedTs, (DateTime?)null ).CreateMany( 6 );
            mockRankRepository.Setup( m => m.RankStatuses ).Returns( CreateAsyncQueryable( expectedStatuses ) );

            var result = await unitUnderTest.GetStatusesAsync( rankId, userId, CancellationToken.None );

            Assert.IsTrue( expectedStatuses.SequenceEqual( result ) );
        }

        [Test]
        public async Task RecordCompletionAsync_PreviousRanksNotApproved_NoDataShouldBeUpdated_AndTheResponseSuccessFlagShouldBeFalse()
        {
            var unitUnderTest = this.CreateProvider();
            var rankForStatus = _fixture.Build<RankStatusUpdateModel>().Create();
            mockRpHelpers.Setup( m => m.AllPreviousRanksComplete( rankForStatus.RankId, USERID, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( false ) );

            var result = await unitUnderTest.RecordCompletionAsync( rankForStatus, USERID, CancellationToken.None );

            Assert.IsFalse( result.Success );
            Assert.AreEqual( "You must complete the Ranks in order.", result.Error );
        }

        [Test]
        public async Task RecordCompletionAsync_ExistingStatusFound_NoDataShouldBeUpdated_AndTheResponseSuccessFlagShouldBeFalse()
        {
            var unitUnderTest = this.CreateProvider();
            var rankForStatus = _fixture.Build<RankStatusUpdateModel>().Create();
            var savedStatus = _fixture.Build<RankStatus>()
                .With( s => s.RankId, rankForStatus.RankId )
                .With( s => s.RankRequirementId, rankForStatus.RankRequirementId )
                .With( s => s.UserId, USERID )
                .With( s => s.RecalledByWarriorTs, (DateTime?)null )
                .With( s => s.ReturnedTs, (DateTime?)null )
                .Create();
            mockRankRepository.Setup( m => m.RankStatuses ).Returns( CreateAsyncQueryable( new[] { savedStatus } ) );
            mockRpHelpers.Setup( m => m.AllPreviousRanksComplete( rankForStatus.RankId, USERID, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( true ) );

            var result = await unitUnderTest.RecordCompletionAsync( rankForStatus, USERID, CancellationToken.None );

            Assert.IsFalse( result.Success );
            Assert.AreEqual( "You have already completed this requirement.", result.Error );
        }

        [Test]
        public async Task RecordCompletionAsync_NonVoidUnapprovedApprovalRecordFound_NoDataShouldBeUpdated_AndTheResponseSuccessFlagShouldBeFalse()
        {
            var unitUnderTest = this.CreateProvider();
            var rankForStatus = _fixture.Build<RankStatusUpdateModel>().Create();
            mockRankRepository.Setup( m => m.RankStatuses ).Returns( CreateAsyncQueryable( Array.Empty<RankStatus>() ) );
            var pendingApproval = _fixture.Build<RankApproval>().With( r => r.RankId, rankForStatus.RankId ).With( r => r.UserId, USERID ).With( r => r.ApprovedAt, (DateTime?)null ).With( r => r.RecalledByWarriorTs, (DateTime?)null ).With( r => r.ReturnedTs, (DateTime?)null ).Create();
            mockRankRepository.Setup( m => m.RankApprovals ).Returns( CreateAsyncQueryable( new[] { pendingApproval } ) );
            mockRpHelpers.Setup( m => m.AllPreviousRanksComplete( rankForStatus.RankId, USERID, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( true ) );

            var result = await unitUnderTest.RecordCompletionAsync( rankForStatus, USERID, CancellationToken.None );

            Assert.IsFalse( result.Success );
            Assert.AreEqual( "There is currently a pending approval record.  Your Guardian must approve it before you can continue.", result.Error );
        }

        [Test]
        public async Task RecordCompletionAsync_NoApprovalRecordFound_AndDifferenceIsLessThan30_StatusShouldBeUpdated_AndTheResponseSuccessFlagShouldBeTrue()
        {
            var unitUnderTest = this.CreateProvider();
            var rankForStatus = _fixture.Build<RankStatusUpdateModel>().Create();
            mockRankRepository.Setup( m => m.RankStatuses ).Returns( CreateAsyncQueryable( Array.Empty<RankStatus>() ) );
            mockRankRepository.Setup( m => m.RankApprovals ).Returns( CreateAsyncQueryable( Array.Empty<RankApproval>() ) );
            mockRpHelpers.Setup( m => m.GetTotalCompletedPercent( rankForStatus.RankId, USERID, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( 10 ) );
            mockRpHelpers.Setup( m => m.AllPreviousRanksComplete( rankForStatus.RankId, USERID, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( true ) );
            var dummyDateTime = DateTime.UtcNow;
            mockDateTimeProvider.Setup( m => m.GetCurrentDateTime() ).Returns( dummyDateTime );
            var newRankStatus = _fixture.Build<RankStatus>().Create();
            mockRankMapper.Setup( m => m.CreateRankStatus( rankForStatus.RankId, rankForStatus.RankRequirementId, dummyDateTime, null, USERID ) ).Returns( newRankStatus );
            mockRankRepository.Setup( m => m.Add( newRankStatus ) );
            mockUnitOfWork.Setup( m => m.SaveChangesAsync( It.IsAny<CancellationToken>() ) ).ReturnsAsync( 1 );

            var result = await unitUnderTest.RecordCompletionAsync( rankForStatus, USERID, CancellationToken.None );

            Assert.IsTrue( result.Success );
            Assert.AreSame( newRankStatus, result.Status );
        }

        [Test]
        public async Task RecordCompletionAsync_NoApprovalRecordFound_AndNoStatusFoundForAnyRequirement_StatusShouldBeUpdated_AndTheResponseSuccessFlagShouldBeTrue()
        {
            var unitUnderTest = this.CreateProvider();
            var rankForStatus = _fixture.Build<RankStatusUpdateModel>().Create();
            mockRankRepository.Setup( m => m.RankStatuses ).Returns( CreateAsyncQueryable( Array.Empty<RankStatus>() ) );
            mockRankRepository.Setup( m => m.RankApprovals ).Returns( CreateAsyncQueryable( Array.Empty<RankApproval>() ) );
            mockRpHelpers.Setup( m => m.GetTotalCompletedPercent( rankForStatus.RankId, USERID, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( 10 ) );
            mockRpHelpers.Setup( m => m.AllPreviousRanksComplete( rankForStatus.RankId, USERID, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( true ) );
            var dummyDateTime = DateTime.UtcNow;
            mockDateTimeProvider.Setup( m => m.GetCurrentDateTime() ).Returns( dummyDateTime );
            var newRankStatus = _fixture.Build<RankStatus>().Create();
            mockRankMapper.Setup( m => m.CreateRankStatus( rankForStatus.RankId, rankForStatus.RankRequirementId, dummyDateTime, null, USERID ) ).Returns( newRankStatus );
            mockRankRepository.Setup( m => m.Add( newRankStatus ) );
            mockUnitOfWork.Setup( m => m.SaveChangesAsync( It.IsAny<CancellationToken>() ) ).ReturnsAsync( 1 );

            var result = await unitUnderTest.RecordCompletionAsync( rankForStatus, USERID, CancellationToken.None );

            Assert.IsTrue( result.Success );
            Assert.AreSame( newRankStatus, result.Status );
        }

        [Test]
        public async Task RecordCompletionAsync_ApprovedApprovalRecordFound_AndDifferenceIsLessThan30_StatusShouldBeUpdated_AndTheResponseSuccessFlagShouldBeTrue()
        {
            var unitUnderTest = this.CreateProvider();
            var rankForStatus = _fixture.Build<RankStatusUpdateModel>().Create();
            var approvedRecord = _fixture.Build<RankApproval>().With( r => r.RankId, rankForStatus.RankId ).With( r => r.UserId, USERID ).With( r => r.PercentComplete, 50 ).With( r => r.ApprovedAt, DateTime.UtcNow ).With( r => r.RecalledByWarriorTs, (DateTime?)null ).With( r => r.ReturnedTs, (DateTime?)null ).Create();
            mockRankRepository.Setup( m => m.RankStatuses ).Returns( CreateAsyncQueryable( Array.Empty<RankStatus>() ) );
            mockRankRepository.Setup( m => m.RankApprovals ).Returns( CreateAsyncQueryable( new[] { approvedRecord } ) );
            mockRpHelpers.Setup( m => m.GetTotalCompletedPercent( rankForStatus.RankId, USERID, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( 60 ) );
            mockRpHelpers.Setup( m => m.AllPreviousRanksComplete( rankForStatus.RankId, USERID, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( true ) );
            var dummyDateTime = DateTime.UtcNow;
            mockDateTimeProvider.Setup( m => m.GetCurrentDateTime() ).Returns( dummyDateTime );
            var newRankStatus = _fixture.Build<RankStatus>().Create();
            mockRankMapper.Setup( m => m.CreateRankStatus( rankForStatus.RankId, rankForStatus.RankRequirementId, dummyDateTime, null, USERID ) ).Returns( newRankStatus );
            mockRankRepository.Setup( m => m.Add( newRankStatus ) );
            mockUnitOfWork.Setup( m => m.SaveChangesAsync( It.IsAny<CancellationToken>() ) ).ReturnsAsync( 1 );

            var result = await unitUnderTest.RecordCompletionAsync( rankForStatus, USERID, CancellationToken.None );

            Assert.IsTrue( result.Success );
            Assert.AreSame( newRankStatus, result.Status );
        }

        [Test]
        public async Task RecordCompletionAsync_ApprovedApprovalRecordFound_AndDifferenceIsGreaterThan30_StatusShouldNotBeUpdated_AndTheResponseSuccessFlagShouldBeTrue()
        {
            var unitUnderTest = this.CreateProvider();
            var rankForStatus = _fixture.Build<RankStatusUpdateModel>().Create();
            var approvedRecord = _fixture.Build<RankApproval>().With( r => r.RankId, rankForStatus.RankId ).With( r => r.UserId, USERID ).With( r => r.PercentComplete, 20 ).With( r => r.ApprovedAt, DateTime.UtcNow ).With( r => r.RecalledByWarriorTs, (DateTime?)null ).With( r => r.ReturnedTs, (DateTime?)null ).Create();
            mockRankRepository.Setup( m => m.RankStatuses ).Returns( CreateAsyncQueryable( Array.Empty<RankStatus>() ) );
            mockRankRepository.Setup( m => m.RankApprovals ).Returns( CreateAsyncQueryable( new[] { approvedRecord } ) );
            mockRpHelpers.Setup( m => m.GetTotalCompletedPercent( rankForStatus.RankId, USERID, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( 60 ) );
            mockRpHelpers.Setup( m => m.AllPreviousRanksComplete( rankForStatus.RankId, USERID, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( true ) );

            var result = await unitUnderTest.RecordCompletionAsync( rankForStatus, USERID, CancellationToken.None );

            Assert.IsFalse( result.Success );
        }

        [Test]
        public async Task RecordCompletionAsync_NoApprovalRecordFound_AndDifferenceIsGreaterThan30_StatusShouldNotBeUpdated_AndTheResponseSuccessFlagShouldBeTrue()
        {
            var unitUnderTest = this.CreateProvider();
            var rankForStatus = _fixture.Build<RankStatusUpdateModel>().Create();
            mockRankRepository.Setup( m => m.RankStatuses ).Returns( CreateAsyncQueryable( Array.Empty<RankStatus>() ) );
            mockRankRepository.Setup( m => m.RankApprovals ).Returns( CreateAsyncQueryable( Array.Empty<RankApproval>() ) );
            mockRpHelpers.Setup( m => m.GetTotalCompletedPercent( rankForStatus.RankId, USERID, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( 40 ) );
            mockRpHelpers.Setup( m => m.AllPreviousRanksComplete( rankForStatus.RankId, USERID, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( true ) );

            var result = await unitUnderTest.RecordCompletionAsync( rankForStatus, USERID, CancellationToken.None );

            Assert.IsFalse( result.Success );
        }

        [Test]
        public async Task PostRankStatusAsync()
        {
            var unitUnderTest = this.CreateProvider();
            var rankStatus = _fixture.Build<RankStatus>().Create();
            mockRankRepository.Setup( m => m.Add( rankStatus ) );
            mockUnitOfWork.Setup( m => m.SaveChangesAsync( It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( 1 ) );

            var result = await unitUnderTest.PostRankStatusAsync( rankStatus, CancellationToken.None );

            Assert.AreSame( rankStatus, result );
            mockRankRepository.Verify( m => m.Add( rankStatus ), Times.Once );
        }

        [Test]
        public async Task DeleteRankStatusAsync_WhenRankStatusFound_TheRecalledByWarriorTsShouldBeSet()
        {
            var unitUnderTest = this.CreateProvider();
            var rankStatus = _fixture.Build<RankStatusUpdateModel>().Create();
            var existing = _fixture.Build<RankStatus>()
                .With( s => s.RankId, rankStatus.RankId )
                .With( s => s.RankRequirementId, rankStatus.RankRequirementId )
                .With( s => s.UserId, USERID )
                .With( s => s.GuardianCompleted, (DateTime?)null )
                .With( s => s.RecalledByWarriorTs, (DateTime?)null )
                .With( s => s.ReturnedTs, (DateTime?)null )
                .Create();
            mockRankRepository.Setup( m => m.RankStatuses ).Returns( CreateAsyncQueryable( new[] { existing } ) );
            mockProofRepository.Setup( m => m.Attachments ).Returns( CreateAsyncQueryable( Array.Empty<ProofOfCompletionAttachment>() ) );
            mockRankRepository.Setup( m => m.RankStatusCrosses ).Returns( CreateAsyncQueryable( Array.Empty<RankStatusCompletedCross>() ) );
            mockRankRepository.Setup( m => m.RankStatusRings ).Returns( CreateAsyncQueryable( Array.Empty<RankStatusCompletedRing>() ) );
            mockDateTimeProvider.Setup( m => m.GetCurrentDateTime() ).Returns( DateTime.UtcNow );
            mockRankRepository.Setup( m => m.Update( existing ) );
            mockUnitOfWork.Setup( m => m.SaveChangesAsync( It.IsAny<CancellationToken>() ) ).ReturnsAsync( 1 );

            var result = await unitUnderTest.DeleteRankStatusAsync( rankStatus, USERID, CancellationToken.None );

            Assert.IsTrue( result.Success );
            Assert.IsNotNull( existing.RecalledByWarriorTs );
        }

        [Test]
        public async Task DeleteRankStatusAsync_WhenRankStatusFoundButAlreadyApproved_TheRecalledByWarriorTsShouldNotBeSet()
        {
            var unitUnderTest = this.CreateProvider();
            var rankStatus = _fixture.Build<RankStatusUpdateModel>().Create();
            var existing = _fixture.Build<RankStatus>()
                .With( s => s.RankId, rankStatus.RankId )
                .With( s => s.RankRequirementId, rankStatus.RankRequirementId )
                .With( s => s.UserId, USERID )
                .With( s => s.GuardianCompleted, DateTime.UtcNow )
                .With( s => s.RecalledByWarriorTs, (DateTime?)null )
                .With( s => s.ReturnedTs, (DateTime?)null )
                .Create();
            mockRankRepository.Setup( m => m.RankStatuses ).Returns( CreateAsyncQueryable( new[] { existing } ) );

            var response = await unitUnderTest.DeleteRankStatusAsync( rankStatus, USERID, CancellationToken.None );

            Assert.IsFalse( response.Success );
            Assert.AreEqual( "This requirement completion cannot be undone because it has already been approved", response.Error );
        }
    }
}
