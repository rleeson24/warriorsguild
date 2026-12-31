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
using WarriorsGuild.Data.Models.Rings;
using WarriorsGuild.Data.Models.Rings.Status;
using WarriorsGuild.DataAccess;
using WarriorsGuild.DataAccess.Models;
using WarriorsGuild.Email;
using WarriorsGuild.Helpers.Utilities;
using WarriorsGuild.Providers;
using WarriorsGuild.Rings;
using WarriorsGuild.Rings.Mappers;
using WarriorsGuild.Rings.Models.Status;
using WarriorsGuild.Storage;
using static WarriorsGuild.Tests.TestHelpers;

namespace WarriorsGuild.Tests.Providers
{
    [TestFixture]
    public class RingsProviderTests
    {
        protected Fixture _fixture = new Fixture();
        private Guid USERID = Guid.NewGuid();
        private MockRepository mockRepository;

        private Mock<IRingRepository> mockRingRepository;
        private Mock<IProofOfCompletionRepository> mockProofRepository;
        private Mock<IAccountRepository> mockAccountRepository;
        private Mock<IUnitOfWork> mockUnitOfWork;
        private Mock<IRingMapper> mockRingMapper;
        private Mock<IDateTimeProvider> mockDateTimeProvider;
        private Mock<IBlobProvider> mockAttachmentProvider;
        private Mock<IUserProvider> mockUserProvider;
        private Mock<IEmailProvider> emailProvider;
        private Mock<IHttpContextAccessor> httpContextAccessor;
        private Mock<ILogger<RingsProvider>> logger;

        [SetUp]
        public void SetUp()
        {
            this.mockRepository = new MockRepository( MockBehavior.Strict );

            this.mockRingRepository = this.mockRepository.Create<IRingRepository>();
            this.mockProofRepository = this.mockRepository.Create<IProofOfCompletionRepository>();
            this.mockAccountRepository = this.mockRepository.Create<IAccountRepository>();
            this.mockUnitOfWork = this.mockRepository.Create<IUnitOfWork>();
            this.mockRingMapper = this.mockRepository.Create<IRingMapper>();
            this.mockUserProvider = this.mockRepository.Create<IUserProvider>();
            this.mockDateTimeProvider = this.mockRepository.Create<IDateTimeProvider>();
            this.mockAttachmentProvider = this.mockRepository.Create<IBlobProvider>();
            this.emailProvider = this.mockRepository.Create<IEmailProvider>();
            this.httpContextAccessor = this.mockRepository.Create<IHttpContextAccessor>();
            this.logger = this.mockRepository.Create<ILogger<RingsProvider>>();
        }

        [TearDown]
        public void TearDown()
        {
            this.mockRepository.VerifyAll();
        }

        private RingsProvider CreateProvider()
        {
            return new RingsProvider(
                this.mockRingRepository.Object,
                this.mockProofRepository.Object,
                this.mockAccountRepository.Object,
                CreateQueryExecutor(),
                this.mockUnitOfWork.Object,
                this.mockRingMapper.Object,
                this.mockDateTimeProvider.Object,
                this.mockUserProvider.Object,
                this.mockAttachmentProvider.Object, emailProvider.Object, httpContextAccessor.Object, logger.Object );
        }

        [Test]
        public async Task Get_Returns_Compiled_Ring_Tuple_From_RepoAsync()
        {
            var unitUnderTest = this.CreateProvider();
            var expectedResult = _fixture.Build<Ring>().With( r => r.IsPinned, false ).With( r => r.Requirements, new List<RingRequirement>() ).CreateMany( 8 ).ToArray();
            mockRingRepository.Setup( m => m.Rings ).Returns( CreateAsyncQueryable( expectedResult ) );

            var result = await unitUnderTest.GetListAsync( Guid.Empty, CancellationToken.None );

            Assert.IsTrue( expectedResult.OrderBy( r => r.Index ).SequenceEqual( result ) );
        }

        [Test]
        public async Task GetListAsync_SetsPinAndCompleteFlagsFromRawRows()
        {
            var unitUnderTest = this.CreateProvider();
            var pinned = new Ring { Id = Guid.NewGuid(), Name = "Pinned", Index = 1, Requirements = new List<RingRequirement>() };
            var completed = new Ring { Id = Guid.NewGuid(), Name = "Completed", Index = 2, Requirements = new List<RingRequirement>() };
            mockRingRepository.Setup( m => m.Rings ).Returns( CreateAsyncQueryable( new[] { pinned, completed } ) );
            mockRingRepository.Setup( m => m.PinnedRings ).Returns( CreateAsyncQueryable( new[] { new PinnedRing { UserId = USERID, RingId = pinned.Id } } ) );
            mockRingRepository.Setup( m => m.RingApprovals ).Returns( CreateAsyncQueryable( new[]
            {
                new RingApproval { UserId = USERID, RingId = completed.Id, ApprovedAt = DateTime.UtcNow, CompletedAt = DateTime.UtcNow }
            } ) );

            var result = (await unitUnderTest.GetListAsync( USERID, CancellationToken.None )).ToArray();

            Assert.IsTrue( result.Single( r => r.Id == pinned.Id ).IsPinned );
            Assert.IsFalse( result.Single( r => r.Id == pinned.Id ).IsCompleted );
            Assert.IsTrue( result.Single( r => r.Id == completed.Id ).IsCompleted );
            Assert.IsFalse( result.Single( r => r.Id == completed.Id ).IsPinned );
        }

        [Test]
        public async Task GetPublic_Returns_value_from_repoAsync()
        {
            var unitUnderTest = this.CreateProvider();
            var rings = _fixture.Build<Ring>().CreateMany( 3 ).ToArray();
            mockRingRepository.Setup( m => m.Rings ).Returns( CreateAsyncQueryable( rings ) );

            var result = await unitUnderTest.GetPublicAsync( CancellationToken.None );

            Assert.AreSame( rings.OrderBy( r => r.Index ).First(), result );
        }

        [Test]
        public async Task Get_StateUnderTest_ExpectedBehavior1()
        {
            var unitUnderTest = this.CreateProvider();
            var ring = _fixture.Build<Ring>().Create();
            mockRingRepository.Setup( m => m.Rings ).Returns( CreateAsyncQueryable( new[] { ring } ) );

            var result = await unitUnderTest.GetAsync( ring.Id, CancellationToken.None );

            Assert.AreSame( ring, result );
        }

        [Test]
        public async Task Update_If_the_ring_exists_Call_the_repo_to_update_it()
        {
            var unitUnderTest = this.CreateProvider();
            var id = Guid.NewGuid();
            var ring = _fixture.Build<Ring>().Create();
            var existingRing = _fixture.Build<Ring>().With( r => r.Id, id ).Create();

            mockRingRepository.Setup( m => m.FindRingAsync( id, It.IsAny<CancellationToken>() ) ).ReturnsAsync( existingRing );
            mockRingRepository.Setup( m => m.Update( existingRing ) );
            mockUnitOfWork.Setup( m => m.SaveChangesAsync( It.IsAny<CancellationToken>() ) ).ReturnsAsync( 1 );

            await unitUnderTest.UpdateAsync( id, ring, CancellationToken.None );

            Assert.AreEqual( existingRing.Name, ring.Name );
            Assert.AreEqual( existingRing.Description, ring.Description );
            Assert.AreEqual( existingRing.Type, ring.Type );
        }

        [Test]
        public async Task Update_If_the_ring_does_not_exist_Does_not_call_the_repo_to_update_it()
        {
            var unitUnderTest = this.CreateProvider();
            var id = Guid.NewGuid();
            var ring = _fixture.Build<Ring>().Create();
            mockRingRepository.Setup( m => m.FindRingAsync( id, It.IsAny<CancellationToken>() ) ).ReturnsAsync( (Ring)null );

            await unitUnderTest.UpdateAsync( id, ring, CancellationToken.None );

            mockRingRepository.Verify( m => m.Update( It.IsAny<Ring>() ), Times.Never() );
        }

        [Test]
        public async Task RecordCompletionAsync_ExistingStatusFound_NoDataShouldBeUpdated_AndTheResponseSuccessFlagShouldBeFalse()
        {
            var unitUnderTest = this.CreateProvider();
            var ringForStatus = _fixture.Build<RingStatusUpdateModel>().Create();
            var savedStatus = _fixture.Build<RingStatus>()
                .With( s => s.RingId, ringForStatus.RingId )
                .With( s => s.RingRequirementId, ringForStatus.RingRequirementId )
                .With( s => s.UserId, USERID )
                .With( s => s.RecalledByWarriorTs, (DateTime?)null )
                .With( s => s.ReturnedTs, (DateTime?)null )
                .Create();
            mockRingRepository.Setup( m => m.RingStatuses ).Returns( CreateAsyncQueryable( new[] { savedStatus } ) );

            var result = await unitUnderTest.RecordCompletionAsync( ringForStatus, USERID, CancellationToken.None );

            Assert.IsFalse( result.Success );
            Assert.AreEqual( "You have already completed this requirement.", result.Error );
        }

        [Test]
        public async Task RecordCompletionAsync_NonVoidUnapprovedApprovalRecordFound_NoDataShouldBeUpdated_AndTheResponseSuccessFlagShouldBeFalse()
        {
            var unitUnderTest = this.CreateProvider();
            var ringForStatus = _fixture.Build<RingStatusUpdateModel>().Create();
            var pendingApproval = _fixture.Build<RingApproval>().With( r => r.RingId, ringForStatus.RingId ).With( r => r.UserId, USERID ).With( r => r.ApprovedAt, (DateTime?)null ).With( r => r.RecalledByWarriorTs, (DateTime?)null ).With( r => r.ReturnedTs, (DateTime?)null ).Create();
            mockRingRepository.Setup( m => m.RingStatuses ).Returns( CreateAsyncQueryable( Array.Empty<RingStatus>() ) );
            mockRingRepository.Setup( m => m.RingApprovals ).Returns( CreateAsyncQueryable( new[] { pendingApproval } ) );

            var result = await unitUnderTest.RecordCompletionAsync( ringForStatus, USERID, CancellationToken.None );

            Assert.IsFalse( result.Success );
            Assert.AreEqual( "There is currently a pending approval record.  Your Guardian must approve it before you can continue.", result.Error );
        }

        [Test]
        public async Task RecordCompletionAsync_NoApprovalRecordFound_AndDifferenceBetweenTotalPercentCompletedAndLastApprovedPercentIsLessThan30_StatusShouldBeUpdated_AndTheResponseSuccessFlagShouldBeTrue()
        {
            await AssertSuccessfulRingCompletion( Array.Empty<RingApproval>() );
        }

        [Test]
        public async Task RecordCompletionAsync_NoApprovalRecordFound_AndNoStatusFoundForAnyRequirement_StatusShouldBeUpdated_AndTheResponseSuccessFlagShouldBeTrue()
        {
            await AssertSuccessfulRingCompletion( Array.Empty<RingApproval>() );
        }

        [Test]
        public async Task RecordCompletionAsync_ApprovedApprovalRecordFoundAndDifferenceBetweenTotalPercentCompletedAndLastApprovedPercentIsLessThan30_StatusShouldBeUpdated_AndNoApprovalRecordCreated_AndTheResponseSuccessFlagShouldBeTrue()
        {
            var ringForStatus = _fixture.Build<RingStatusUpdateModel>().Create();
            var approvedRecord = _fixture.Build<RingApproval>().With( r => r.RingId, ringForStatus.RingId ).With( r => r.UserId, USERID ).With( r => r.ApprovedAt, DateTime.UtcNow ).With( r => r.RecalledByWarriorTs, (DateTime?)null ).With( r => r.ReturnedTs, (DateTime?)null ).Create();
            await AssertSuccessfulRingCompletion( new[] { approvedRecord }, ringForStatus );
        }

        [Test]
        public async Task RecordCompletionAsync_PercentCompletedIs100_StatusShouldBeUpdated_AndTheResponseSuccessFlagShouldBeTrue()
        {
            var ringForStatus = _fixture.Build<RingStatusUpdateModel>().Create();
            var approvedRecord = _fixture.Build<RingApproval>().With( r => r.RingId, ringForStatus.RingId ).With( r => r.UserId, USERID ).With( r => r.ApprovedAt, DateTime.UtcNow ).With( r => r.RecalledByWarriorTs, (DateTime?)null ).With( r => r.ReturnedTs, (DateTime?)null ).Create();
            await AssertSuccessfulRingCompletion( new[] { approvedRecord }, ringForStatus );
        }

        [Test]
        public async Task GetPendingApprovalsAsync_Given_no_approval_records_Returns_an_empty_list()
        {
            var unitUnderTest = this.CreateProvider();
            mockRingRepository.Setup( m => m.RingApprovalsWithRing ).Returns( CreateAsyncQueryable( Array.Empty<RingApproval>() ) );

            var result = await unitUnderTest.GetPendingApprovalsAsync( USERID, CancellationToken.None );

            Assert.IsFalse( result.Any() );
        }

        [Test]
        public async Task GetPendingApprovalsAsync_Given_no_unapproved_approval_records_Returns_an_empty_list()
        {
            var unitUnderTest = this.CreateProvider();
            var approved = _fixture.Build<RingApproval>().With( r => r.UserId, USERID ).With( r => r.ApprovedAt, DateTime.UtcNow ).Without( r => r.RecalledByWarriorTs ).Without( r => r.ReturnedTs ).Create();
            mockRingRepository.Setup( m => m.RingApprovalsWithRing ).Returns( CreateAsyncQueryable( new[] { approved } ) );

            var result = await unitUnderTest.GetPendingApprovalsAsync( USERID, CancellationToken.None );

            Assert.IsFalse( result.Any() );
        }

        [Test]
        public async Task GetPendingApprovalsAsync_Given_an_unapproved_approval_record_Returns_the_approval_record_with_recently_completed_requirements()
        {
            var unitUnderTest = this.CreateProvider();
            var approvalRelatedRingId = Guid.NewGuid();
            var relatedRequirements = _fixture.Build<RingRequirement>().With( rr => rr.RingId, approvalRelatedRingId ).CreateMany( 8 ).ToArray();
            var unconfirmedReqs = relatedRequirements.Skip( 3 ).Take( 3 ).ToArray();
            var statuses = unconfirmedReqs.Select( rr => _fixture.Build<RingStatus>()
                .With( s => s.RingId, approvalRelatedRingId )
                .With( s => s.RingRequirementId, rr.Id )
                .With( s => s.UserId, USERID )
                .With( s => s.GuardianCompleted, (DateTime?)null )
                .Without( s => s.RecalledByWarriorTs )
                .Without( s => s.ReturnedTs )
                .Create() ).ToArray();
            var ring = _fixture.Build<Ring>().With( r => r.Id, approvalRelatedRingId ).Create();
            var approval = _fixture.Build<RingApproval>()
                .With( r => r.RingId, approvalRelatedRingId )
                .With( r => r.UserId, USERID )
                .With( r => r.Ring, ring )
                .Without( r => r.ApprovedAt )
                .Without( r => r.RecalledByWarriorTs )
                .Without( r => r.ReturnedTs )
                .Create();
            mockRingRepository.Setup( m => m.RingApprovalsWithRing ).Returns( CreateAsyncQueryable( new[] { approval } ) );
            mockRingRepository.Setup( m => m.RingRequirements ).Returns( CreateAsyncQueryable( relatedRequirements ) );
            mockRingRepository.Setup( m => m.RingStatuses ).Returns( CreateAsyncQueryable( statuses ) );

            var result = await unitUnderTest.GetPendingApprovalsAsync( USERID, CancellationToken.None );

            Assert.AreEqual( 1, result.Count() );
            var resultRecord = result.First();
            Assert.AreEqual( approval.Id, resultRecord.ApprovalRecordId );
            Assert.AreEqual( approvalRelatedRingId, resultRecord.RingId );
            Assert.AreEqual( ring.Name, resultRecord.RingName );
            Assert.AreEqual( ring.ImageUploaded, resultRecord.RingImageUploaded );
            Assert.IsTrue( resultRecord.UnconfirmedRequirements.Select( r => r.Id ).SequenceEqual( unconfirmedReqs.Select( r => r.Id ) ) );
        }

        [Test]
        public async Task GetPendingApprovalsAsync_Given_a_list_of_approval_records_Returns_the_approval_records_with_related_recently_completed_requirements()
        {
            var unitUnderTest = this.CreateProvider();
            var ringId1 = Guid.NewGuid();
            var ringId2 = Guid.NewGuid();
            var reqs1 = _fixture.Build<RingRequirement>().With( rr => rr.RingId, ringId1 ).CreateMany( 3 ).ToArray();
            var reqs2 = _fixture.Build<RingRequirement>().With( rr => rr.RingId, ringId2 ).CreateMany( 3 ).ToArray();
            var statuses = reqs1.Concat( reqs2 ).Select( rr => _fixture.Build<RingStatus>()
                .With( s => s.RingId, rr.RingId )
                .With( s => s.RingRequirementId, rr.Id )
                .With( s => s.UserId, USERID )
                .With( s => s.GuardianCompleted, (DateTime?)null )
                .Without( s => s.RecalledByWarriorTs )
                .Without( s => s.ReturnedTs )
                .Create() ).ToArray();
            var ring1 = _fixture.Build<Ring>().With( r => r.Id, ringId1 ).Create();
            var ring2 = _fixture.Build<Ring>().With( r => r.Id, ringId2 ).Create();
            var approval1 = PendingApproval( ring1, USERID );
            var approval2 = PendingApproval( ring2, USERID );
            mockRingRepository.Setup( m => m.RingApprovalsWithRing ).Returns( CreateAsyncQueryable( new[] { approval1, approval2 } ) );
            mockRingRepository.Setup( m => m.RingRequirements ).Returns( CreateAsyncQueryable( reqs1.Concat( reqs2 ) ) );
            mockRingRepository.Setup( m => m.RingStatuses ).Returns( CreateAsyncQueryable( statuses ) );

            var result = await unitUnderTest.GetPendingApprovalsAsync( USERID, CancellationToken.None );

            Assert.AreEqual( 2, result.Count() );
            Assert.AreEqual( approval1.Id, result.First().ApprovalRecordId );
            Assert.AreEqual( approval2.Id, result.Skip( 1 ).First().ApprovalRecordId );
        }

        [Test]
        public async Task ApproveProgressAsync_GivenRankTheRingApprovalRecordUserIsNotRelatedToCurrentUser_NothingShouldBeDoneAndTheResultShouldBeFalse()
        {
            var unitUnderTest = this.CreateProvider();
            var approvalRecordId = Guid.NewGuid();
            var myUserId = Guid.NewGuid();
            var relatedApprovalRecord = _fixture.Build<RingApproval>().With( r => r.Id, approvalRecordId ).With( r => r.UserId, USERID ).Create();
            mockRingRepository.Setup( m => m.FindApprovalAsync( approvalRecordId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( relatedApprovalRecord );
            mockUserProvider.Setup( m => m.UserIsRelatedToWarrior( myUserId, USERID, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( false ) );

            var result = await unitUnderTest.ApproveProgressAsync( approvalRecordId, myUserId, CancellationToken.None );

            Assert.IsFalse( result.Success );
            Assert.AreEqual( "Invalid user was supplied for status update", result.Error );
        }

        [Test]
        public async Task ApproveProgressAsync_GivenRingTheRingApprovalRecordDoesNotExist_NothingShouldBeDoneAndTheResultShouldBeFalse()
        {
            var unitUnderTest = this.CreateProvider();
            var approvalRecordId = Guid.NewGuid();
            mockRingRepository.Setup( m => m.FindApprovalAsync( approvalRecordId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( (RingApproval)null );

            var result = await unitUnderTest.ApproveProgressAsync( approvalRecordId, Guid.NewGuid(), CancellationToken.None );

            Assert.IsFalse( result.Success );
            Assert.AreEqual( "The approval record was not found", result.Error );
        }

        [Test]
        public async Task ApproveProgressAsync_GivenRingTheRingApprovalRecordIsAlreadyApproved_NothingShouldBeDoneAndTheResultShouldBeFalse()
        {
            var unitUnderTest = this.CreateProvider();
            var approvalRecordId = Guid.NewGuid();
            var myUserId = Guid.NewGuid();
            var relatedApprovalRecord = _fixture.Build<RingApproval>().With( r => r.Id, approvalRecordId ).With( r => r.UserId, USERID ).With( r => r.ApprovedAt, DateTime.UtcNow ).Create();
            mockRingRepository.Setup( m => m.FindApprovalAsync( approvalRecordId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( relatedApprovalRecord );
            mockUserProvider.Setup( m => m.UserIsRelatedToWarrior( myUserId, USERID, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( true ) );

            var result = await unitUnderTest.ApproveProgressAsync( approvalRecordId, myUserId, CancellationToken.None );

            Assert.IsFalse( result.Success );
            Assert.AreEqual( "This ring has already been approved", result.Error );
        }

        [Test]
        public async Task ApproveProgressAsync_GivenRingTheRingApprovalRecordIsFoundAndIsNotApproved_TheApprovalInformationShouldBeSetAndAllUnconfirmedStatusesConfirmedAndTheResultShouldBeTrue()
        {
            var unitUnderTest = this.CreateProvider();
            var approvalRecordId = Guid.NewGuid();
            var myUserId = Guid.NewGuid();
            var relatedApprovalRecord = _fixture.Build<RingApproval>().With( r => r.Id, approvalRecordId ).With( r => r.UserId, USERID ).With( r => r.ApprovedAt, (DateTime?)null ).Create();
            mockUserProvider.Setup( m => m.UserIsRelatedToWarrior( myUserId, USERID, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( true ) );
            mockRingRepository.Setup( m => m.FindApprovalAsync( approvalRecordId, It.IsAny<CancellationToken>() ) ).ReturnsAsync( relatedApprovalRecord );

            var requirementStatus = _fixture.Build<RingStatus>().With( rs => rs.RingId, relatedApprovalRecord.RingId ).With( rs => rs.UserId, USERID ).CreateMany( 5 ).ToList();
            requirementStatus.Skip( 2 ).First().GuardianCompleted = null;
            requirementStatus.Skip( 2 ).First().RecalledByWarriorTs = null;
            requirementStatus.Skip( 2 ).First().ReturnedTs = null;
            requirementStatus.Skip( 3 ).First().GuardianCompleted = null;
            requirementStatus.Skip( 3 ).First().RecalledByWarriorTs = null;
            requirementStatus.Skip( 3 ).First().ReturnedTs = null;
            requirementStatus.Skip( 4 ).First().GuardianCompleted = null;
            requirementStatus.Skip( 4 ).First().RecalledByWarriorTs = null;
            requirementStatus.Skip( 4 ).First().ReturnedTs = null;
            var dummyApprovalDate = DateTime.UtcNow.AddDays( -3 );
            var dummyStatuses = _fixture.Build<RingStatus>().With( rs => rs.GuardianCompleted, dummyApprovalDate ).CreateMany( 4 );
            requirementStatus.AddRange( dummyStatuses );
            mockRingRepository.Setup( m => m.RingStatuses ).Returns( CreateAsyncQueryable( requirementStatus ) );
            var currentDateTime = DateTime.UtcNow;
            mockDateTimeProvider.Setup( m => m.GetCurrentDateTime() ).Returns( currentDateTime );
            foreach ( var status in requirementStatus.Skip( 2 ).Take( 3 ) )
            {
                mockRingRepository.Setup( m => m.Update( status ) );
            }
            mockRingRepository.Setup( m => m.Update( relatedApprovalRecord ) );
            mockUnitOfWork.Setup( m => m.SaveChangesAsync( It.IsAny<CancellationToken>() ) ).ReturnsAsync( 1 );

            var result = await unitUnderTest.ApproveProgressAsync( approvalRecordId, myUserId, CancellationToken.None );

            Assert.IsTrue( result.Success );
            Assert.IsNull( result.Error );
            Assert.AreEqual( currentDateTime, requirementStatus.Skip( 2 ).First().GuardianCompleted );
            Assert.AreEqual( currentDateTime, requirementStatus.Skip( 3 ).First().GuardianCompleted );
            Assert.AreEqual( currentDateTime, requirementStatus.Skip( 4 ).First().GuardianCompleted );
            foreach ( var d in dummyStatuses )
            {
                Assert.AreEqual( dummyApprovalDate, d.GuardianCompleted );
            }
            Assert.AreEqual( currentDateTime, relatedApprovalRecord.ApprovedAt );
        }

        [Test]
        public async Task PostRingStatusAsync()
        {
            var unitUnderTest = this.CreateProvider();
            var ringStatus = _fixture.Build<RingStatus>().Create();
            mockRingRepository.Setup( m => m.Add( ringStatus ) );
            mockUnitOfWork.Setup( m => m.SaveChangesAsync( It.IsAny<CancellationToken>() ) ).ReturnsAsync( 1 );

            var result = await unitUnderTest.PostRingStatusAsync( ringStatus, CancellationToken.None );

            Assert.AreEqual( ringStatus, result );
        }

        [Test]
        public async Task DeleteRingStatusAsync()
        {
            var unitUnderTest = this.CreateProvider();
            var ringStatus = _fixture.Build<RingStatusUpdateModel>().Create();
            var existing = _fixture.Build<RingStatus>()
                .With( rs => rs.RingId, ringStatus.RingId )
                .With( rs => rs.RingRequirementId, ringStatus.RingRequirementId )
                .With( rs => rs.UserId, USERID )
                .With( rs => rs.RecalledByWarriorTs, (DateTime?)null )
                .With( rs => rs.ReturnedTs, (DateTime?)null )
                .With( rs => rs.GuardianCompleted, (DateTime?)null )
                .Create();
            var attachments = _fixture.Build<ProofOfCompletionAttachment>()
                .With( a => a.RequirementId, ringStatus.RingRequirementId )
                .With( a => a.UserId, USERID )
                .CreateMany( 2 )
                .ToArray();
            mockRingRepository.Setup( m => m.RingStatuses ).Returns( CreateAsyncQueryable( new[] { existing } ) );
            mockProofRepository.Setup( m => m.Attachments ).Returns( CreateAsyncQueryable( attachments ) );
            mockDateTimeProvider.Setup( m => m.GetCurrentDateTime() ).Returns( DateTime.UtcNow );
            mockRingRepository.Setup( m => m.Update( existing ) );
            foreach ( var poc in attachments )
            {
                mockProofRepository.Setup( m => m.SetDeleted( poc ) );
            }
            mockUnitOfWork.Setup( m => m.SaveChangesAsync( It.IsAny<CancellationToken>() ) ).ReturnsAsync( 1 );

            await unitUnderTest.DeleteRingStatusAsync( ringStatus, USERID, CancellationToken.None );

            Assert.IsTrue( existing.RecalledByWarriorTs.HasValue );
        }

        [Test]
        public async Task DeleteRingStatusAsync_WhenRingStatusFoundButAlreadyApproved_TheRecalledByWarriorTsShouldNotBeSet()
        {
            var unitUnderTest = this.CreateProvider();
            var ringStatus = _fixture.Build<RingStatusUpdateModel>().Create();
            var existing = _fixture.Build<RingStatus>()
                .With( rs => rs.RingId, ringStatus.RingId )
                .With( rs => rs.RingRequirementId, ringStatus.RingRequirementId )
                .With( rs => rs.UserId, USERID )
                .With( rs => rs.RecalledByWarriorTs, (DateTime?)null )
                .With( rs => rs.ReturnedTs, (DateTime?)null )
                .With( rs => rs.GuardianCompleted, DateTime.UtcNow )
                .Create();
            mockRingRepository.Setup( m => m.RingStatuses ).Returns( CreateAsyncQueryable( new[] { existing } ) );

            var response = await unitUnderTest.DeleteRingStatusAsync( ringStatus, USERID, CancellationToken.None );

            Assert.IsFalse( response.Success );
            Assert.AreEqual( "This requirement completion cannot be undone because it has already been approved", response.Error );
        }

        private async Task AssertSuccessfulRingCompletion( RingApproval[] approvals, RingStatusUpdateModel ringForStatus = null )
        {
            var unitUnderTest = this.CreateProvider();
            ringForStatus = ringForStatus ?? _fixture.Build<RingStatusUpdateModel>().Create();
            mockRingRepository.Setup( m => m.RingStatuses ).Returns( CreateAsyncQueryable( Array.Empty<RingStatus>() ) );
            mockRingRepository.Setup( m => m.RingApprovals ).Returns( CreateAsyncQueryable( approvals ) );
            var dummyDateTime = DateTime.UtcNow;
            mockDateTimeProvider.Setup( m => m.GetCurrentDateTime() ).Returns( dummyDateTime );
            var newRingStatus = _fixture.Build<RingStatus>().Create();
            mockRingMapper.Setup( m => m.CreateRingStatus( ringForStatus.RingId, ringForStatus.RingRequirementId, dummyDateTime, null, USERID ) ).Returns( newRingStatus );
            mockRingRepository.Setup( m => m.Add( newRingStatus ) );
            mockUnitOfWork.Setup( m => m.SaveChangesAsync( It.IsAny<CancellationToken>() ) ).ReturnsAsync( 1 );

            var result = await unitUnderTest.RecordCompletionAsync( ringForStatus, USERID, CancellationToken.None );

            Assert.IsTrue( result.Success );
        }

        [Test]
        public async Task GetRequirementsWithStatusAsync_LoadsAttachmentsForTheRingInOneQuery()
        {
            var unitUnderTest = this.CreateProvider();
            var ringId = Guid.NewGuid();
            var requirement = new RingRequirement { Id = Guid.NewGuid(), RingId = ringId, RequireAttachment = true, Index = 1 };
            var status = new RingStatus { RingId = ringId, RingRequirementId = requirement.Id, UserId = USERID };
            var attachment = new ProofOfCompletionAttachment { Id = Guid.NewGuid(), RequirementId = requirement.Id, UserId = USERID, StorageKey = "proof", FileExtension = ".pdf" };
            var viewModel = new WarriorsGuild.Rings.ViewModels.RingRequirementViewModel();
            mockRingRepository.Setup( m => m.RingRequirements ).Returns( CreateAsyncQueryable( new[] { requirement } ) );
            mockRingRepository.Setup( m => m.RingStatuses ).Returns( CreateAsyncQueryable( new[] { status } ) );
            mockProofRepository.Setup( m => m.Attachments ).Returns( CreateAsyncQueryable( new[] { attachment } ) );
            mockRingMapper.Setup( m => m.CreateRequirementViewModel( requirement, status, It.IsAny<IEnumerable<WarriorsGuild.Data.Models.Ranks.MinimalGoalDetail>>() ) ).Returns( viewModel );

            var result = await unitUnderTest.GetRequirementsWithStatusAsync( ringId, USERID, CancellationToken.None );

            Assert.AreSame( viewModel, result.Single() );
        }

        [Test]
        public async Task GetWarriorIdsWithPendingApprovalsAsync_ReturnsWarriorsWithUnapprovedRings()
        {
            var unitUnderTest = this.CreateProvider();
            var pendingWarrior = Guid.NewGuid();
            var approvedWarrior = Guid.NewGuid();
            mockRingRepository.Setup( m => m.RingApprovals ).Returns( CreateAsyncQueryable( new[]
            {
                new RingApproval { UserId = pendingWarrior, RingId = Guid.NewGuid() },
                new RingApproval { UserId = approvedWarrior, RingId = Guid.NewGuid(), ApprovedAt = DateTime.UtcNow }
            } ) );

            var result = await unitUnderTest.GetWarriorIdsWithPendingApprovalsAsync( new[] { pendingWarrior, approvedWarrior }, CancellationToken.None );

            Assert.AreEqual( pendingWarrior, result.Single() );
        }

        private RingApproval PendingApproval( Ring ring, Guid userId )
        {
            return _fixture.Build<RingApproval>()
                .With( r => r.RingId, ring.Id )
                .With( r => r.UserId, userId )
                .With( r => r.Ring, ring )
                .Without( r => r.ApprovedAt )
                .Without( r => r.RecalledByWarriorTs )
                .Without( r => r.ReturnedTs )
                .Create();
        }
    }
}
