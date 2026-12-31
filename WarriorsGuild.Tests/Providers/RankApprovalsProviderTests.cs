using AutoFixture;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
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
using WarriorsGuild.Email;
using WarriorsGuild.Helpers.Utilities;
using WarriorsGuild.Providers;
using WarriorsGuild.Ranks;
using WarriorsGuild.Ranks.Mappers;
using WarriorsGuild.Ranks.ViewModels;
using static WarriorsGuild.Tests.TestHelpers;

namespace WarriorsGuild.Tests.Providers
{
    [TestFixture]
    public class RankApprovalsProviderTests
    {
        protected Fixture _fixture = new Fixture();
        private MockRepository mockRepository;

        private Guid USERID = Guid.NewGuid();

        private Mock<IUnitOfWork> mockUnitOfWork;
        private Mock<IAccountRepository> mockAccountRepository;
        private Mock<IRankRepository> mockRankRepository;
        private Mock<IRankMapper> mockRankMapper;
        private Mock<IDateTimeProvider> mockDateTimeProvider;
        private Mock<IRanksProviderHelpers> mockRpHelpers;
        private Mock<IUserProvider> mockUserProvider;
        private Mock<ILogger<RanksProvider>> mockLogger;
        private Mock<IEmailProvider> mockEmailProvider;
        private Mock<IHttpContextAccessor> mockHttpContextAccessor;
        private Mock<IProofOfCompletionRepository> mockProofRepository;

        [SetUp]
        public void SetUp()
        {
            this.mockRepository = new MockRepository( MockBehavior.Strict );

            this.mockUnitOfWork = this.mockRepository.Create<IUnitOfWork>();
            this.mockAccountRepository = this.mockRepository.Create<IAccountRepository>();
            this.mockRankRepository = this.mockRepository.Create<IRankRepository>();
            this.mockRankMapper = this.mockRepository.Create<IRankMapper>();
            this.mockUserProvider = this.mockRepository.Create<IUserProvider>();
            this.mockDateTimeProvider = this.mockRepository.Create<IDateTimeProvider>();
            this.mockRpHelpers = this.mockRepository.Create<IRanksProviderHelpers>();
            this.mockLogger = this.mockRepository.Create<ILogger<RanksProvider>>();
            this.mockEmailProvider = this.mockRepository.Create<IEmailProvider>();
            this.mockHttpContextAccessor = this.mockRepository.Create<IHttpContextAccessor>();
            this.mockProofRepository = this.mockRepository.Create<IProofOfCompletionRepository>();
        }

        [TearDown]
        public void TearDown()
        {
            this.mockRepository.VerifyAll();
        }

        private RankApprovalsProvider CreateProvider()
        {
            return new RankApprovalsProvider(
                this.mockUnitOfWork.Object,
                this.mockRankRepository.Object,
                this.mockAccountRepository.Object,
                this.mockProofRepository.Object,
                CreateQueryExecutor(),
                this.mockRankMapper.Object,
                this.mockDateTimeProvider.Object,
                this.mockRpHelpers.Object,
                this.mockUserProvider.Object,
                this.mockLogger.Object,
                this.mockEmailProvider.Object,
                this.mockHttpContextAccessor.Object );
        }

        [Test]
        public async Task ReturnAsync_WhenTheApprovalIsApproved_SetsReturned()
        {
            var unitUnderTest = this.CreateProvider();
            var guardianId = Guid.NewGuid();
            var warriorId = Guid.NewGuid();
            var approval = new RankApproval
            {
                Id = Guid.NewGuid(),
                UserId = warriorId,
                ApprovedAt = DateTime.UtcNow,
                Rank = new Rank { Name = "Squire" }
            };
            mockRankRepository.Setup( m => m.RankApprovalsWithRank ).Returns( CreateAsyncQueryable( new[] { approval } ) );
            mockUserProvider.Setup( m => m.UserIsRelatedToWarrior( guardianId, warriorId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( true );
            mockRankRepository.Setup( m => m.FindApprovalAsync( approval.Id, It.IsAny<CancellationToken>() ) ).ReturnsAsync( approval );
            mockDateTimeProvider.Setup( m => m.GetCurrentDateTime() ).Returns( DateTime.UtcNow );
            mockUnitOfWork.Setup( m => m.SaveChangesAsync( It.IsAny<CancellationToken>() ) ).ReturnsAsync( 1 );
            mockAccountRepository.Setup( m => m.GetUserByIdAsync( warriorId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( new ApplicationUser { Email = "warrior@example.com", FirstName = "Ada", LastName = "Lovelace" } );
            mockAccountRepository.Setup( m => m.GetUserByIdAsync( guardianId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( new ApplicationUser { FirstName = "Grace", LastName = "Hopper" } );
            mockEmailProvider.Setup( m => m.SendAsync( It.IsAny<string>(), It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), EmailView.Generic, It.IsAny<CancellationToken>() ) ).Returns( Task.CompletedTask );

            var result = await unitUnderTest.ReturnAsync( approval.Id, guardianId, "needs work", CancellationToken.None );

            Assert.IsTrue( result );
            Assert.IsNotNull( approval.ReturnedTs );
            Assert.AreEqual( "needs work", approval.ReturnedReason );
            Assert.AreEqual( guardianId, approval.ReturnedBy );
        }

        [Test]
        public async Task ReturnAsync_WhenTheApprovalIsNotApproved_ReturnsFalse()
        {
            var unitUnderTest = this.CreateProvider();
            var guardianId = Guid.NewGuid();
            var warriorId = Guid.NewGuid();
            var approval = new RankApproval
            {
                Id = Guid.NewGuid(),
                UserId = warriorId,
                Rank = new Rank { Name = "Squire" }
            };
            mockRankRepository.Setup( m => m.RankApprovalsWithRank ).Returns( CreateAsyncQueryable( new[] { approval } ) );

            var result = await unitUnderTest.ReturnAsync( approval.Id, guardianId, "needs work", CancellationToken.None );

            Assert.IsFalse( result );
            Assert.IsNull( approval.ReturnedTs );
        }

        [Test]
        public async Task GetPendingApprovalsAsync_Given_no_approval_records_Returns_an_empty_list()
        {
            var unitUnderTest = this.CreateProvider();
            mockRankRepository.Setup( m => m.RankApprovalsWithRank ).Returns( CreateAsyncQueryable( Array.Empty<RankApproval>() ) );

            var result = await unitUnderTest.GetPendingApprovalsAsync( USERID, CancellationToken.None );

            Assert.IsFalse( result.Any() );
        }

        [Test]
        public async Task GetPendingApprovalsAsync_Given_no_unapproved_approval_records_Returns_an_empty_list()
        {
            var unitUnderTest = this.CreateProvider();
            var approved = _fixture.Build<RankApproval>().With( ra => ra.UserId, USERID ).With( ra => ra.ApprovedAt, DateTime.UtcNow ).Without( ra => ra.RecalledByWarriorTs ).Without( ra => ra.ReturnedTs ).Create();
            mockRankRepository.Setup( m => m.RankApprovalsWithRank ).Returns( CreateAsyncQueryable( new[] { approved } ) );

            var result = await unitUnderTest.GetPendingApprovalsAsync( USERID, CancellationToken.None );

            Assert.IsFalse( result.Any() );
        }

        [Test]
        public async Task GetPendingApprovalsAsync_Given_an_unapproved_approval_record_Returns_the_approval_record_with_recently_completed_requirements_and_associated_Rings()
        {
            await AssertPendingApprovals( requireRing: true, requireCross: false, requireAttachment: false );
        }

        [Test]
        public async Task GetPendingApprovalsAsync_Given_an_unapproved_approval_record_Returns_the_approval_record_with_recently_completed_requirements_and_associated_Crosses()
        {
            await AssertPendingApprovals( requireRing: false, requireCross: true, requireAttachment: false );
        }

        [Test]
        public async Task GetPendingApprovalsAsync_Given_an_unapproved_approval_record_Returns_the_approval_record_with_recently_completed_requirements_and_associated_Attachments()
        {
            await AssertPendingApprovals( requireRing: false, requireCross: false, requireAttachment: true );
        }

        [Test]
        public async Task ApproveProgressAsync_GivenRankTheRankApprovalRecordUserIsNotRelatedToCurrentUser_NothingShouldBeDoneAndTheResultShouldBeFalse()
        {
            var unitUnderTest = this.CreateProvider();
            var approvalRecordId = Guid.NewGuid();
            var userIdForStatuses = USERID;
            var myUserId = Guid.NewGuid();
            var relatedApprovalRecord = _fixture.Build<RankApproval>().With( r => r.Id, approvalRecordId ).With( r => r.UserId, userIdForStatuses ).Create();
            mockRankRepository.Setup( m => m.FindApprovalAsync( approvalRecordId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( relatedApprovalRecord );
            mockUserProvider.Setup( m => m.UserIsRelatedToWarrior( myUserId, userIdForStatuses, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( false ) );

            var result = await unitUnderTest.ApproveProgressAsync( approvalRecordId, myUserId, CancellationToken.None );

            Assert.IsFalse( result.Success );
            Assert.AreEqual( "Invalid user was supplied for status update", result.Error );
        }

        [Test]
        public async Task ApproveProgressAsync_GivenRankTheRankApprovalRecordDoesNotExist_NothingShouldBeDoneAndTheResultShouldBeFalse()
        {
            var unitUnderTest = this.CreateProvider();
            var approvalRecordId = Guid.NewGuid();
            mockRankRepository.Setup( m => m.FindApprovalAsync( approvalRecordId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( (RankApproval)null );

            var result = await unitUnderTest.ApproveProgressAsync( approvalRecordId, USERID, CancellationToken.None );

            Assert.IsFalse( result.Success );
            Assert.AreEqual( "The approval record was not found", result.Error );
        }

        [Test]
        public async Task ApproveProgressAsync_GivenTheRankApprovalRecordCorrespondingToTheUserDoesNotExist_NothingShouldBeDoneAndTheResultShouldBeFalse()
        {
            var unitUnderTest = this.CreateProvider();
            var approvalRecordId = Guid.NewGuid();
            mockRankRepository.Setup( m => m.FindApprovalAsync( approvalRecordId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( (RankApproval)null );

            var result = await unitUnderTest.ApproveProgressAsync( approvalRecordId, USERID, CancellationToken.None );

            Assert.IsFalse( result.Success );
            Assert.AreEqual( "The approval record was not found", result.Error );
        }

        [Test]
        public async Task ApproveProgressAsync_GivenRankTheRankApprovalRecordIsAlreadyApproved_NothingShouldBeDoneAndTheResultShouldBeFalse()
        {
            var unitUnderTest = this.CreateProvider();
            var approvalRecordId = Guid.NewGuid();
            var userIdForStatuses = USERID;
            var myUserId = Guid.NewGuid();
            var relatedApprovalRecord = _fixture.Build<RankApproval>().With( r => r.Id, approvalRecordId ).With( r => r.UserId, userIdForStatuses ).With( r => r.ApprovedAt, DateTime.UtcNow ).Create();
            mockRankRepository.Setup( m => m.FindApprovalAsync( approvalRecordId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( relatedApprovalRecord );
            mockUserProvider.Setup( m => m.UserIsRelatedToWarrior( myUserId, userIdForStatuses, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( true ) );

            var result = await unitUnderTest.ApproveProgressAsync( approvalRecordId, myUserId, CancellationToken.None );

            Assert.IsFalse( result.Success );
            Assert.AreEqual( "This stage has already been approved", result.Error );
        }

        [Test]
        public async Task ApproveProgressAsync_GivenRankTheRankApprovalRecordIsFoundAndIsNotApproved_AndAllRelatedRingsAndCrossesAreApproved_TheApprovalInformationShouldBeSetAndAllUnconfirmedStatusesConfirmedAndTheResultShouldBeTrue()
        {
            var unitUnderTest = this.CreateProvider();
            var approvalRecordId = Guid.NewGuid();
            var userIdForStatuses = USERID;
            var myUserId = Guid.NewGuid();
            var relatedApprovalRecord = _fixture.Build<RankApproval>().With( r => r.Id, approvalRecordId ).With( r => r.UserId, userIdForStatuses ).With( r => r.ApprovedAt, (DateTime?)null ).Create();
            mockRankRepository.Setup( m => m.FindApprovalAsync( approvalRecordId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( relatedApprovalRecord );

            var requirementStatus = _fixture.Build<RankStatus>().With( rs => rs.RankId, relatedApprovalRecord.RankId ).With( rs => rs.UserId, userIdForStatuses ).CreateMany( 2 ).ToList();
            var unapprovedRequirements = _fixture.Build<RankStatus>()
                                                .With( rs => rs.RankId, relatedApprovalRecord.RankId )
                                                .With( rs => rs.UserId, userIdForStatuses )
                                                .With( rs => rs.GuardianCompleted, (DateTime?)null )
                                                .With( rs => rs.RecalledByWarriorTs, (DateTime?)null )
                                                .With( rs => rs.ReturnedTs, (DateTime?)null )
                                                .CreateMany( 3 )
                                                .ToArray();
            var dummyApprovalDate = DateTime.UtcNow.AddDays( -3 );
            var dummyStatuses = _fixture.Build<RankStatus>().With( rs => rs.GuardianCompleted, dummyApprovalDate ).CreateMany( 4 );
            requirementStatus.AddRange( unapprovedRequirements );
            requirementStatus.AddRange( dummyStatuses );
            mockRankRepository.Setup( m => m.RankStatuses ).Returns( CreateAsyncQueryable( requirementStatus ) );

            var currentDateTime = DateTime.UtcNow;
            mockDateTimeProvider.Setup( m => m.GetCurrentDateTime() ).Returns( currentDateTime );
            mockUserProvider.Setup( m => m.UserIsRelatedToWarrior( myUserId, userIdForStatuses, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( true ) );
            mockRpHelpers.Setup( m => m.AllAssociatedRingsAndCrossesAreCompletedAndApprovedAsync( relatedApprovalRecord.RankId,
                                                                                                    It.Is<IEnumerable<Guid>>( arg => unapprovedRequirements.Select( s => s.RankRequirementId ).SequenceEqual( arg ) ),
                                                                                                    relatedApprovalRecord.UserId, It.IsAny<CancellationToken>() ) )
                        .Returns( Task.FromResult( true ) );
            foreach ( var status in unapprovedRequirements )
            {
                mockRankRepository.Setup( m => m.Update( status ) );
            }
            mockUnitOfWork.Setup( m => m.SaveChangesAsync( It.IsAny<CancellationToken>() ) ).ReturnsAsync( 1 );

            var result = await unitUnderTest.ApproveProgressAsync( approvalRecordId, myUserId, CancellationToken.None );

            Assert.IsTrue( result.Success );
            Assert.IsNull( result.Error );
            Assert.AreEqual( currentDateTime, unapprovedRequirements[ 0 ].GuardianCompleted );
            Assert.AreEqual( currentDateTime, unapprovedRequirements[ 1 ].GuardianCompleted );
            Assert.AreEqual( currentDateTime, unapprovedRequirements[ 2 ].GuardianCompleted );
            foreach ( var d in dummyStatuses )
            {
                Assert.AreEqual( dummyApprovalDate, d.GuardianCompleted );
            }
            Assert.AreEqual( currentDateTime, relatedApprovalRecord.ApprovedAt );
        }

        [Test]
        public async Task ApproveProgressAsync_GivenRankTheRankApprovalRecordIsFoundAndIsNotApproved_AndNotAllRelatedRingsAndCrossesAreApproved_NothingShouldBeApprovedAndTheResultShouldBeFalse()
        {
            var unitUnderTest = this.CreateProvider();
            var approvalRecordId = Guid.NewGuid();
            var userIdForStatuses = USERID;
            var myUserId = Guid.NewGuid();
            var relatedApprovalRecord = _fixture.Build<RankApproval>().With( r => r.Id, approvalRecordId ).With( r => r.UserId, userIdForStatuses ).With( r => r.ApprovedAt, (DateTime?)null ).Create();
            mockRankRepository.Setup( m => m.FindApprovalAsync( approvalRecordId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( relatedApprovalRecord );

            var unapprovedRequirements = _fixture.Build<RankStatus>()
                                                .With( rs => rs.RankId, relatedApprovalRecord.RankId )
                                                .With( rs => rs.UserId, userIdForStatuses )
                                                .With( rs => rs.GuardianCompleted, (DateTime?)null )
                                                .With( rs => rs.RecalledByWarriorTs, (DateTime?)null )
                                                .With( rs => rs.ReturnedTs, (DateTime?)null )
                                                .CreateMany( 3 )
                                                .ToArray();
            mockRankRepository.Setup( m => m.RankStatuses ).Returns( CreateAsyncQueryable( unapprovedRequirements ) );
            mockUserProvider.Setup( m => m.UserIsRelatedToWarrior( myUserId, userIdForStatuses, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( true ) );
            mockRpHelpers.Setup( m => m.AllAssociatedRingsAndCrossesAreCompletedAndApprovedAsync( relatedApprovalRecord.RankId,
                                                                                                    It.Is<IEnumerable<Guid>>( arg => unapprovedRequirements.Select( s => s.RankRequirementId ).SequenceEqual( arg ) ),
                                                                                                    relatedApprovalRecord.UserId, It.IsAny<CancellationToken>() ) )
                        .Returns( Task.FromResult( false ) );

            var result = await unitUnderTest.ApproveProgressAsync( approvalRecordId, myUserId, CancellationToken.None );

            Assert.IsFalse( result.Success );
            Assert.AreEqual( "All Crosses and Rings must be approved before you can approve the promotion", result.Error );
        }

        private async Task AssertPendingApprovals( bool requireRing, bool requireCross, bool requireAttachment )
        {
            var unitUnderTest = this.CreateProvider();
            var userIdForStatuses = USERID;
            var approvalRelatedRankId = Guid.NewGuid();
            var relatedRequirements = _fixture.Build<RankRequirement>().With( rr => rr.RankId, approvalRelatedRankId ).CreateMany( 8 ).ToArray();
            var unapprovedRelatedStatuses = relatedRequirements.Skip( 3 ).Take( 3 ).Select( rr => _fixture.Build<RankStatus>().With( rs => rs.RankId, approvalRelatedRankId )
                                                                                                            .With( rs => rs.RankRequirementId, rr.Id )
                                                                                                          .With( rs => rs.GuardianCompleted, (DateTime?)null )
                                                                                                          .With( rs => rs.UserId, userIdForStatuses )
                                                                                                          .Without( ra => ra.RecalledByWarriorTs ).Without( ra => ra.ReturnedTs ).Create() ).ToArray();
            var rank = _fixture.Build<Rank>().With( r => r.Id, approvalRelatedRankId ).Create();
            var approvalRecord = _fixture.Build<RankApproval>()
                .Without( ra => ra.ApprovedAt )
                .Without( ra => ra.RecalledByWarriorTs )
                .Without( ra => ra.ReturnedTs )
                .With( ra => ra.UserId, userIdForStatuses )
                .With( ra => ra.RankId, approvalRelatedRankId )
                .With( ra => ra.Rank, rank )
                .Create();
            mockRankRepository.Setup( m => m.RankApprovalsWithRank ).Returns( CreateAsyncQueryable( new[] { approvalRecord } ) );
            mockRankRepository.Setup( m => m.RankStatuses ).Returns( CreateAsyncQueryable( unapprovedRelatedStatuses ) );
            mockRankRepository.Setup( m => m.RankRequirements ).Returns( CreateAsyncQueryable( relatedRequirements ) );
            var i = 0;
            var reqViewModels = new List<RankRequirementViewModel>();
            foreach ( var a in relatedRequirements.Skip( 3 ).Take( 3 ) )
            {
                a.RequireRing = requireRing && i % 2 == 0;
                a.RequireCross = requireCross && i % 2 == 0;
                a.RequireAttachment = requireAttachment && i % 2 == 0;
                var relatedStatus = unapprovedRelatedStatuses.Single( s => s.RankRequirementId == a.Id );
                var viewModel = _fixture.Build<RankRequirementViewModel>().Create();
                reqViewModels.Add( viewModel );
                mockRankMapper.Setup( m => m.CreateRequirementViewModel( a, relatedStatus.WarriorCompleted, null, It.IsAny<IEnumerable<MinimalRingDetail>>(), It.IsAny<IEnumerable<MinimalCrossDetail>>(), It.IsAny<IEnumerable<MinimalGoalDetail>>() ) ).Returns( viewModel );
                i++;
            }
            if ( requireRing )
            {
                mockRankRepository.Setup( m => m.RankStatusRingsWithRing ).Returns( CreateAsyncQueryable( Array.Empty<WarriorsGuild.DataAccess.Models.RankStatusCompletedRing>() ) );
            }
            if ( requireCross )
            {
                mockRankRepository.Setup( m => m.RankCrossesWithCross ).Returns( CreateAsyncQueryable( Array.Empty<RankRequirementCross>() ) );
            }
            if ( requireAttachment )
            {
                mockProofRepository.Setup( m => m.Attachments ).Returns( CreateAsyncQueryable( Array.Empty<WarriorsGuild.DataAccess.Models.ProofOfCompletionAttachment>() ) );
            }

            var result = await unitUnderTest.GetPendingApprovalsAsync( userIdForStatuses, CancellationToken.None );

            Assert.AreEqual( 1, result.Count() );
            var resultRecord = result.First();
            Assert.AreEqual( approvalRecord.Id, resultRecord.ApprovalRecordId );
            Assert.AreEqual( approvalRecord.PercentComplete, resultRecord.PercentComplete );
            Assert.AreEqual( approvalRecord.RankId, resultRecord.RankId );
            Assert.AreEqual( approvalRecord.Rank.Name, resultRecord.RankName );
            Assert.AreEqual( approvalRecord.Rank.ImageUploaded, resultRecord.RankImageUploaded );
            Assert.IsTrue( resultRecord.UnconfirmedRequirements.SequenceEqual( reqViewModels ) );
        }

        [Test]
        public async Task GetWarriorIdsWithPendingApprovalsAsync_ReturnsWarriorsWithUnapprovedRanks()
        {
            var unitUnderTest = this.CreateProvider();
            var pendingWarrior = Guid.NewGuid();
            var approvedWarrior = Guid.NewGuid();
            mockRankRepository.Setup( m => m.RankApprovals ).Returns( CreateAsyncQueryable( new[]
            {
                new RankApproval { UserId = pendingWarrior, RankId = Guid.NewGuid() },
                new RankApproval { UserId = approvedWarrior, RankId = Guid.NewGuid(), ApprovedAt = DateTime.UtcNow }
            } ) );

            var result = await unitUnderTest.GetWarriorIdsWithPendingApprovalsAsync( new[] { pendingWarrior, approvedWarrior }, CancellationToken.None );

            Assert.AreEqual( pendingWarrior, result.Single() );
        }
    }
}
