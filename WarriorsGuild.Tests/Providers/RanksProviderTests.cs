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
using WarriorsGuild.Helpers.Utilities;
using WarriorsGuild.Models;
using WarriorsGuild.Ranks;
using WarriorsGuild.Ranks.Mappers;
using WarriorsGuild.Ranks.Models;
using WarriorsGuild.Ranks.ViewModels;
using WarriorsGuild.Storage;
using WarriorsGuild.Storage.Models;
using static WarriorsGuild.Tests.TestHelpers;

namespace WarriorsGuild.Tests.Providers
{
    [TestFixture]
    public class RanksProviderTests
    {
        protected Fixture _fixture = new Fixture();
        private MockRepository mockRepository;

        private Guid USERID = Guid.NewGuid();

        private Mock<IUnitOfWork> mockUnitOfWork;
        private Mock<IRankRepository> mockRankRepository;
        private Mock<IRankMapper> mockRankMapper;
        private Mock<IBlobProvider> mockAttachmentProvider;
        private Mock<IDateTimeProvider> mockDateTimeProvider;

        [SetUp]
        public void SetUp()
        {
            this.mockRepository = new MockRepository( MockBehavior.Strict );

            this.mockUnitOfWork = this.mockRepository.Create<IUnitOfWork>();
            this.mockRankRepository = this.mockRepository.Create<IRankRepository>();
            this.mockRankMapper = this.mockRepository.Create<IRankMapper>();
            this.mockAttachmentProvider = this.mockRepository.Create<IBlobProvider>();
            this.mockDateTimeProvider = this.mockRepository.Create<IDateTimeProvider>();
        }

        [TearDown]
        public void TearDown()
        {
            this.mockRepository.VerifyAll();
        }

        private RanksProvider CreateProvider()
        {
            return new RanksProvider(
                this.mockUnitOfWork.Object,
                this.mockRankRepository.Object,
                CreateQueryExecutor(),
                this.mockRankMapper.Object,
                this.mockAttachmentProvider.Object,
                this.mockDateTimeProvider.Object );
        }

        [Test]
        public async Task GetListAsync()
        {
            var unitUnderTest = this.CreateProvider();
            var expectedList = _fixture.Build<Rank>().CreateMany( 3 ).ToList();
            mockRankRepository.Setup( m => m.Ranks ).Returns( CreateAsyncQueryable( expectedList ) );

            var result = await unitUnderTest.GetListAsync( USERID, CancellationToken.None );

            Assert.IsTrue( expectedList.OrderBy( r => r.Index ).SequenceEqual( result ) );
        }

        [Test]
        public async Task GetPublicRankAsync()
        {
            var unitUnderTest = this.CreateProvider();
            var expectedList = _fixture.Build<Rank>().CreateMany( 1 ).ToList();
            mockRankRepository.Setup( m => m.Ranks ).Returns( CreateAsyncQueryable( expectedList ) );

            var result = await unitUnderTest.GetPublicAsync( CancellationToken.None );

            Assert.AreEqual( expectedList.Single(), result );
        }

        [Test]
        public async Task GetAsync()
        {
            var unitUnderTest = this.CreateProvider();
            var id = Guid.NewGuid();
            var expectedRank = _fixture.Build<Rank>().Create();
            expectedRank.Id = id;
            mockRankRepository.Setup( m => m.Ranks ).Returns( CreateAsyncQueryable( new[] { expectedRank } ) );

            var result = await unitUnderTest.GetAsync( id, CancellationToken.None );

            Assert.AreEqual( expectedRank, result );
        }

        [Test]
        public async Task GetMyRankAsync_NothingComplete_ShouldReturnNullCompletedAndFirstRankAsWorking()
        {
            var unitUnderTest = this.CreateProvider();
            var rankByIndexResult = new Rank() { Index = 1 };
            var workingRankViewModel = new RankViewModel();
            mockRankRepository.Setup( m => m.RanksWithRequirements ).Returns( CreateAsyncQueryable( Array.Empty<Rank>() ) );
            mockRankRepository.Setup( m => m.Ranks ).Returns( CreateAsyncQueryable( new[] { rankByIndexResult } ) );
            mockRankMapper.Setup( m => m.MapToRankViewModel( rankByIndexResult, 0 ) ).Returns( workingRankViewModel );

            var result = await unitUnderTest.GetCurrentRankAsync( USERID, CancellationToken.None );

            Assert.AreEqual( workingRankViewModel, result.WorkingRank );
        }

        [Test]
        public async Task GetMyRankAsync_PartiallyCompletedFirstRank_ShouldReturnFirstRankCompletedAndFirstRankAsWorking()
        {
            var unitUnderTest = this.CreateProvider();
            var highestRankWithCompletions = _fixture.Build<Rank>().Create();
            highestRankWithCompletions.Requirements = _fixture.Build<RankRequirement>()
                                                                .With( rr => rr.Weight, 10 )
                                                                .With( rr => rr.RankId, highestRankWithCompletions.Id )
                                                                .CreateMany( 10 ).ToList();
            var firstReq = highestRankWithCompletions.Requirements.First();
            var statuses = new List<RankStatus>() {
                       _fixture.Build<RankStatus>()
                                                        .With( rs => rs.RankId, highestRankWithCompletions.Id )
                                                        .With( rs => rs.RankRequirementId, firstReq.Id )
                                                        .With( rs => rs.UserId, USERID )
                                                        .With( rs => rs.RecalledByWarriorTs, (DateTime?)null )
                                                        .With( rs => rs.ReturnedTs, (DateTime?)null )
                                                        .Create()
            };
            mockRankRepository.Setup( m => m.RanksWithRequirements ).Returns( CreateAsyncQueryable( new[] { highestRankWithCompletions } ) );
            mockRankRepository.Setup( m => m.RankStatuses ).Returns( CreateAsyncQueryable( statuses ) );
            var totalPercentCompleted = highestRankWithCompletions.Requirements.Where( r => statuses.Where( s => s.GuardianCompleted.HasValue ).Any( s => s.RankRequirementId == r.Id ) ).Sum( rr => rr.Weight );
            var rankViewModel = _fixture.Build<RankViewModel>().Create();
            mockRankMapper.Setup( m => m.MapToRankViewModel( highestRankWithCompletions, totalPercentCompleted ) ).Returns( rankViewModel );

            var result = await unitUnderTest.GetCurrentRankAsync( USERID, CancellationToken.None );

            Assert.AreEqual( totalPercentCompleted, result.CompletedCompletionPercentage );
            Assert.AreEqual( totalPercentCompleted, result.WorkingCompletionPercentage );
            Assert.AreSame( rankViewModel, result.WorkingRank );
            Assert.AreSame( rankViewModel, result.CompletedRank );
        }

        [Test]
        public async Task GetMyRankAsync_FullyCompletedRank_ShouldReturnHighestFullyCompletedRankAsCompletedAndNextRankAsWorking()
        {
            var unitUnderTest = this.CreateProvider();
            var workingRankPercentageComplete = 0;
            var highestRankWithCompletions = _fixture.Build<Rank>().Create();
            highestRankWithCompletions.Requirements = _fixture.Build<RankRequirement>()
                                                                .With( rr => rr.Weight, 10 )
                                                                .With( rr => rr.RankId, highestRankWithCompletions.Id )
                                                                .CreateMany( 10 ).ToList();
            var statuses = highestRankWithCompletions.Requirements.Select( rr =>
                       _fixture.Build<RankStatus>()
                                                        .With( rs => rs.RankId, highestRankWithCompletions.Id )
                                                        .With( rs => rs.RankRequirementId, rr.Id )
                                                        .With( rs => rs.UserId, USERID )
                                                        .With( rs => rs.GuardianCompleted, DateTime.UtcNow )
                                                        .With( rs => rs.RecalledByWarriorTs, (DateTime?)null )
                                                        .With( rs => rs.ReturnedTs, (DateTime?)null )
                                                        .Create()
            ).ToList();
            mockRankRepository.Setup( m => m.RanksWithRequirements ).Returns( CreateAsyncQueryable( new[] { highestRankWithCompletions } ) );
            mockRankRepository.Setup( m => m.RankStatuses ).Returns( CreateAsyncQueryable( statuses ) );
            var totalPercentCompleted = highestRankWithCompletions.Requirements.Where( r => statuses.Where( s => s.GuardianCompleted.HasValue ).Any( s => s.RankRequirementId == r.Id ) ).Sum( rr => rr.Weight );

            Assert.AreEqual( 100, totalPercentCompleted );

            var completedRankViewModel = _fixture.Build<RankViewModel>().With( r => r.Index, highestRankWithCompletions.Index ).Create();
            var nextRank = _fixture.Build<Rank>().With( r => r.Index, highestRankWithCompletions.Index + 1 ).Create();
            nextRank.Statuses.Clear();
            var workingRankViewModel = _fixture.Build<RankViewModel>().With( r => r.Index, nextRank.Index ).Create();
            mockRankMapper.Setup( m => m.MapToRankViewModel( highestRankWithCompletions, totalPercentCompleted ) ).Returns( completedRankViewModel );
            mockRankRepository.Setup( m => m.Ranks ).Returns( CreateAsyncQueryable( new[] { highestRankWithCompletions, nextRank } ) );
            mockRankMapper.Setup( m => m.MapToRankViewModel( nextRank, workingRankPercentageComplete ) ).Returns( workingRankViewModel );

            var result = await unitUnderTest.GetCurrentRankAsync( USERID, CancellationToken.None );

            Assert.AreEqual( totalPercentCompleted, result.CompletedCompletionPercentage );
            Assert.AreEqual( workingRankPercentageComplete, result.WorkingCompletionPercentage );
            Assert.AreSame( workingRankViewModel, result.WorkingRank );
            Assert.AreSame( completedRankViewModel, result.CompletedRank );
        }

        [Test]
        public async Task UpdateAsync_RankDoesNotExist_UpdateShouldNotBeCalled()
        {
            var unitUnderTest = this.CreateProvider();
            var id = Guid.NewGuid();
            var rank = _fixture.Build<Rank>().Create();
            mockRankRepository.Setup( m => m.RanksWithRequirements ).Returns( CreateAsyncQueryable( Array.Empty<Rank>() ) );

            await unitUnderTest.UpdateAsync( id, rank, CancellationToken.None );
        }

        [Test]
        public async Task UpdateAsync_RankExists_UpdateShouldBeCalled()
        {
            var unitUnderTest = this.CreateProvider();
            var id = Guid.NewGuid();
            var rank = _fixture.Build<Rank>().Create();
            var expectedRank = _fixture.Build<Rank>().With( r => r.Id, id ).Create();
            mockRankRepository.Setup( m => m.RanksWithRequirements ).Returns( CreateAsyncQueryable( new[] { expectedRank } ) );
            mockRankRepository.Setup( m => m.FindRankAsync( id, It.IsAny<CancellationToken>() ) ).ReturnsAsync( expectedRank );
            mockRankRepository.Setup( m => m.Update( expectedRank ) );
            mockUnitOfWork.Setup( m => m.SaveChangesAsync( It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( 1 ) );

            await unitUnderTest.UpdateAsync( id, rank, CancellationToken.None );

            Assert.AreEqual( expectedRank.Name, rank.Name );
            Assert.AreEqual( expectedRank.Description, rank.Description );
            mockRankRepository.Verify( m => m.Update( expectedRank ), Times.Once );
        }

        [Test]
        [TestCase( 0 )]
        [TestCase( 3 )]
        [TestCase( 4 )]
        [TestCase( 7 )]
        [TestCase( 125 )]
        public async Task AddAsync( Int32 maxIndex )
        {
            var unitUnderTest = this.CreateProvider();
            var input = _fixture.Build<CreateRankModel>().Create();
            var newRank = _fixture.Build<Rank>().Create();
            var existing = maxIndex == 0
                ? Array.Empty<Rank>()
                : new[] { _fixture.Build<Rank>().With( r => r.Index, maxIndex ).Create() };
            mockRankRepository.Setup( m => m.Ranks ).Returns( CreateAsyncQueryable( existing ) );
            mockRankMapper.Setup( m => m.CreateRank( input.Description, input.Name, maxIndex + 1 ) ).Returns( newRank );
            mockRankRepository.Setup( m => m.Add( newRank ) );
            mockUnitOfWork.Setup( m => m.SaveChangesAsync( It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( 1 ) );

            var result = await unitUnderTest.AddAsync( input, CancellationToken.None );

            Assert.AreSame( newRank, result );
            mockRankRepository.Verify( m => m.Add( newRank ), Times.Once );
        }

        [Test]
        public async Task DeleteRankAsync_RankExists_DeletesFromRepo()
        {
            var unitUnderTest = this.CreateProvider();
            var id = Guid.NewGuid();
            var rank = _fixture.Build<Rank>().With( r => r.Id, id ).Create();
            mockRankRepository.Setup( m => m.FindRankAsync( id, It.IsAny<CancellationToken>() ) ).ReturnsAsync( rank );
            mockRankRepository.Setup( m => m.Remove( rank ) );
            mockUnitOfWork.Setup( m => m.SaveChangesAsync( It.IsAny<CancellationToken>() ) ).ReturnsAsync( 1 );

            await unitUnderTest.DeleteRankAsync( id, CancellationToken.None );
        }

        [Test]
        public async Task DeleteRankAsync_RankDoesNotExist_DoesNotCallDeleteFromRepo()
        {
            var unitUnderTest = this.CreateProvider();
            var id = Guid.NewGuid();
            mockRankRepository.Setup( m => m.FindRankAsync( id, It.IsAny<CancellationToken>() ) ).ReturnsAsync( (Rank)null );

            await unitUnderTest.DeleteRankAsync( id, CancellationToken.None );
        }

        [Test]
        public async Task UpdateRankOrderAsync()
        {
            var unitUnderTest = this.CreateProvider();
            var expectedRanks = _fixture.Build<Rank>().CreateMany( 3 ).ToList();
            var request = expectedRanks.Select( r => new GoalIndexEntry { Id = r.Id, Index = r.Index } );
            mockRankRepository.Setup( m => m.Ranks ).Returns( CreateAsyncQueryable( expectedRanks ) );
            foreach ( var rank in expectedRanks )
            {
                mockRankRepository.Setup( m => m.FindRankAsync( rank.Id, It.IsAny<CancellationToken>() ) ).ReturnsAsync( rank );
                mockRankRepository.Setup( m => m.Update( rank ) );
            }
            mockUnitOfWork.Setup( m => m.SaveChangesAsync( It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( 1 ) );

            var result = await unitUnderTest.UpdateOrderAsync( request, CancellationToken.None );

            Assert.IsTrue( expectedRanks.OrderBy( r => r.Index ).SequenceEqual( result ) );
        }

        [Test]
        public async Task GetRankImage_ReturnFileResultWithFilePathFromImageProvider()
        {
            var unitUnderTest = this.CreateProvider();
            var id = Guid.NewGuid();
            FileDownloadResult tmpFilePath = _fixture.Create<FileDownloadResult>();
            mockAttachmentProvider.Setup( m => m.DownloadFile( WarriorsGuildFileType.RankImage, id.ToString(), It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( tmpFilePath ) );

            var result = await unitUnderTest.GetImage( id, CancellationToken.None );

            Assert.IsInstanceOf<FileDetail>( result );
            Assert.AreEqual( tmpFilePath.FilePathToServe, result.FilePath );
            Assert.AreEqual( tmpFilePath.ContentType, result.ContentType );
        }

        [Test]
        public async Task UploadImage()
        {
            var unitUnderTest = this.CreateProvider();
            var id = Guid.NewGuid();
            string ext = ".pdf";
            string localFileName = "sadfsadfs";
            string mediaType = "adsfsd";
            Rank rank = _fixture.Create<Rank>();
            mockRankRepository.Setup( m => m.FindRankAsync( id, It.IsAny<CancellationToken>() ) ).ReturnsAsync( rank );
            mockDateTimeProvider.Setup( m => m.GetCurrentDateTime() ).Returns( DateTime.UtcNow );
            mockRankRepository.Setup( m => m.Update( rank ) );
            mockUnitOfWork.Setup( m => m.SaveChangesAsync( It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( 1 ) );

            await unitUnderTest.UploadImageAsync( id, ext, localFileName, mediaType, CancellationToken.None );

            mockRankRepository.Verify( m => m.Update( rank ), Times.Once );
            mockUnitOfWork.Verify( m => m.SaveChangesAsync( It.IsAny<CancellationToken>() ), Times.Once );
        }
    }
}
