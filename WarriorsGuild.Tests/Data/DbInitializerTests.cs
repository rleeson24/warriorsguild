using Moq;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using WarriorsGuild.Crosses;
using WarriorsGuild.Data;
using WarriorsGuild.Data.Models.Crosses;
using static WarriorsGuild.Tests.TestHelpers;

namespace WarriorsGuild.Tests.Data
{
    [TestFixture]
    public class DbInitializerTests
    {
        private static readonly Guid DayQuestionsGuid = new Guid( "df1e6a25-b570-4664-831b-2d31e1b03832" );
        private static readonly Guid SummaryQuestionsGuid = new Guid( "5893b2f4-6ca5-4eed-9ad1-8d1b512574a3" );

        private MockRepository mockRepository;
        private Mock<ICrossRepository> mockCrossRepository;

        [SetUp]
        public void SetUp()
        {
            this.mockRepository = new MockRepository( MockBehavior.Strict );
            this.mockCrossRepository = this.mockRepository.Create<ICrossRepository>();
        }

        [TearDown]
        public void TearDown()
        {
            this.mockRepository.VerifyAll();
        }

        private DbInitializer CreateInitializer()
        {
            return new DbInitializer(
                null,
                null,
                null,
                null,
                null,
                null,
                this.mockCrossRepository.Object,
                null );
        }

        [Test]
        public async Task SeedTemplateCrosses_WhenTheTemplateQueryIsEmpty_AddAsyncIsCalled()
        {
            var initializer = this.CreateInitializer();
            var added = new List<Cross>();
            this.mockCrossRepository.Setup( m => m.GetTemplateCross( It.IsAny<Guid>() ) ).Returns( CreateAsyncQueryable( Array.Empty<Cross>() ) );
            this.mockCrossRepository.Setup( m => m.AddAsync( It.IsAny<Cross>() ) ).ReturnsAsync( ( Cross cross ) =>
            {
                added.Add( cross );
                return cross;
            } );
            this.mockCrossRepository.Setup( m => m.AddQuestionsAsync( It.IsAny<Guid>(), It.IsAny<IEnumerable<CrossQuestion>>() ) ).Returns( Task.CompletedTask );

            await initializer.SeedTemplateCrosses();

            Assert.IsTrue( added.Any( cross => cross.Id == DayQuestionsGuid ) );
            // existingSummaryQuestions == null is never true for an empty array, so the summary template is skipped.
            Assert.IsFalse( added.Any( cross => cross.Id == SummaryQuestionsGuid ) );
        }
    }
}
