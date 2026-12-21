using AutoFixture;
using Microsoft.Net.Http.Headers;
using Moq;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Data.Models.Ranks;
using WarriorsGuild.Helpers.Utilities.Files;
using WarriorsGuild.Ranks;
using WarriorsGuild.Ranks.Models.Status;
using WarriorsGuild.Storage.Models;
using System.Threading;

namespace WarriorsGuild.Tests.Processes
{
    [TestFixture]
    public class RecordCompletionTests
    {
        protected Fixture _fixture = new Fixture();
        private readonly Guid USER_ID;
        private MockRepository mockRepository;

        private Mock<IRanksProvider> mockRanksProvider;
        private Mock<IRanksProviderHelpers> mockRpHelpers;
        private Mock<IRankStatusProvider> mockRankStatusProvider;
        private Mock<IRankRequirementProvider> mockRankRequirementProvider;

        public RecordCompletionTests()
        {
            USER_ID = Guid.NewGuid();
        }

        [SetUp]
        public void SetUp()
        {
            this.mockRepository = new MockRepository( MockBehavior.Strict );

            this.mockRanksProvider = this.mockRepository.Create<IRanksProvider>();
            this.mockRpHelpers = this.mockRepository.Create<IRanksProviderHelpers>();
            this.mockRankStatusProvider = this.mockRepository.Create<IRankStatusProvider>();
            this.mockRankRequirementProvider = this.mockRepository.Create<IRankRequirementProvider>();
        }

        [TearDown]
        public void TearDown()
        {
            this.mockRepository.VerifyAll();
        }

        private RecordCompletion CreateRecordCompletion()
        {
            return new RecordCompletion(
                this.mockRankStatusProvider.Object,
                this.mockRpHelpers.Object,
                mockRankRequirementProvider.Object,
                mockRanksProvider.Object );
        }

        [Test]
        public async Task RecordCompletionAsync_DelegatesToRankStatusProvider_AndReturnsItsResponse()
        {
            var recordCompletion = this.CreateRecordCompletion();
            var rankToUpdate = _fixture.Create<RankStatusUpdateModel>();
            var dbRequirement = _fixture.Create<RankRequirement>();
            var recordCompletionResponse = new RecordCompletionResponse()
            {
                Error = String.Empty,
                Success = true
            };
            mockRankRequirementProvider.Setup( m => m.GetRequirementAsync( rankToUpdate.RankId, rankToUpdate.RankRequirementId, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( dbRequirement ) );
            mockRankStatusProvider.Setup( m => m.RecordCompletionAsync( rankToUpdate, USER_ID, It.IsAny<CancellationToken>() ) ).ReturnsAsync( recordCompletionResponse );

            var result = await recordCompletion.RecordCompletionAsync( rankToUpdate, USER_ID, CancellationToken.None );

            Assert.AreSame( recordCompletionResponse, result );
        }

        [Test]
        public async Task UploadAttachments_WhenPreviousRanksAreNotApproved_ShouldReturnAnEmptyResultList()
        {
            // Arrange
            
            var recordCompletion = this.CreateRecordCompletion();
            var rankId = Guid.NewGuid();
            var reqId = Guid.NewGuid();
            IEnumerable<MultipartFileData> fileData = null;
            var userIdForStatuses = Guid.NewGuid();
            var req =_fixture.Create<RankRequirement>();
            var rank =_fixture.Create<Rank>();
            mockRankRequirementProvider.Setup( m => m.GetRequirementAsync( rankId, reqId, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( req ) );
            mockRanksProvider.Setup( m => m.GetAsync( req.RankId, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( rank ) );
            mockRpHelpers.Setup( m => m.AllPreviousRanksComplete( rankId, userIdForStatuses, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( false ) );

            // Act
            var result = await recordCompletion.UploadAttachmentsForRankReq(
                rankId,
                reqId,
                fileData,
                userIdForStatuses, CancellationToken.None );

            // Assert
            Assert.IsTrue( result.Count() == 0 );
        }

        [Test]
        public async Task UploadAttachments_WhenUploadingFiles_ShouldReturnAResultListWithTheAttachmentGuids()
        {
            var recordCompletion = this.CreateRecordCompletion();
            var rankId = Guid.NewGuid();
            var reqId = Guid.NewGuid();
            var fileData = Enumerable.Range( 0, 3 ).Select( _ => new MultipartFileData
            {
                Content = new byte[] { 1, 2, 3 },
                Extension = ".pdf",
                ContentDisposition = new ContentDispositionHeaderValue( "form-data" ) { FileName = "test.pdf" }
            } ).ToList();
            var userIdForStatuses = Guid.NewGuid();
            var req = _fixture.Create<RankRequirement>();
            var rank = _fixture.Create<Rank>();
            var attachmentGuids = new List<Guid> { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };
            mockRankRequirementProvider.Setup( m => m.GetRequirementAsync( rankId, reqId, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( req ) );
            mockRanksProvider.Setup( m => m.GetAsync( req.RankId, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( rank ) );
            mockRpHelpers.Setup( m => m.AllPreviousRanksComplete( rankId, userIdForStatuses, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( true ) );
            mockRankStatusProvider.Setup( m => m.UploadProofOfCompletionAsync( It.IsAny<string>(), It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<string>(), It.IsAny<CancellationToken>() ) ).ReturnsAsync( new FileUploadResult() );
            var guidQueue = new Queue<Guid>( attachmentGuids );
            mockRankStatusProvider.Setup( m => m.RecordProofOfCompletionDocumentAsync( req.Id, userIdForStatuses, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>() ) ).Returns( () => Task.FromResult( guidQueue.Dequeue() ) );

            var result = await recordCompletion.UploadAttachmentsForRankReq( rankId, reqId, fileData, userIdForStatuses, CancellationToken.None );

            Assert.IsTrue( attachmentGuids.SequenceEqual( result ) );
        }
    }
}
