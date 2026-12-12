using NUnit.Framework;
using System;
using System.Linq;
using WarriorsGuild.Data.Models.Ranks;
using WarriorsGuild.Data.Models.Rings;
using WarriorsGuild.Ranks;
using WarriorsGuild.Ranks.ViewModels;

namespace WarriorsGuild.Tests.Ranks
{
    [TestFixture]
    public class RankValidatorTests
    {
        private RankValidator validator;

        [SetUp]
        public void SetUp()
        {
            this.validator = new RankValidator();
        }

        [Test]
        public void ValidateRequirements_WeightOfZero_ReturnsAnError()
        {
            var errors = this.validator.ValidateRequirements( new[]
            {
                Requirement( 0 )
            } );

            Assert.IsTrue( errors.Contains( "Each requirement weight must be greater than 0" ) );
        }

        [Test]
        public void ValidateRequirements_WeightsThatDoNotSumToZeroOrOneHundred_ReturnsAnError()
        {
            var errors = this.validator.ValidateRequirements( new[]
            {
                Requirement( 40 ),
                Requirement( 10 )
            } ).ToArray();

            Assert.AreEqual( 1, errors.Length );
            Assert.IsTrue( errors[ 0 ].Contains( "must add up to 0 or 100" ) );
            Assert.IsTrue( errors[ 0 ].Contains( "50" ) );
        }

        [Test]
        public void ValidateRequirements_WeightsThatSumToOneHundred_ReturnsNoErrors()
        {
            var errors = this.validator.ValidateRequirements( new[]
            {
                Requirement( 40 ),
                Requirement( 60 )
            } );

            Assert.IsFalse( errors.Any() );
        }

        [Test]
        public void ValidateRequirements_RequireRingWithoutACountOrType_ReturnsAnError()
        {
            var requirement = Requirement( 100 );
            requirement.RequireRing = true;

            var errors = this.validator.ValidateRequirements( new[] { requirement } );

            Assert.IsTrue( errors.Contains( "A ring count must be given when requiring a ring" ) );
        }

        [Test]
        public void ValidateRequirements_RequireRingWithCountAndType_ReturnsNoErrors()
        {
            var requirement = Requirement( 100 );
            requirement.RequireRing = true;
            requirement.RequiredRingCount = 1;
            requirement.RequiredRingType = RingType.Silver;

            var errors = this.validator.ValidateRequirements( new[] { requirement } );

            Assert.IsFalse( errors.Any() );
        }

        [Test]
        public void ValidateRequirements_RequireCrossWhenTheSelectionCountDoesNotMatch_ReturnsAnError()
        {
            var requirement = Requirement( 100 );
            requirement.RequireCross = true;
            requirement.RequiredCrossCount = 1;

            var errors = this.validator.ValidateRequirements( new[] { requirement } );

            Assert.IsTrue( errors.Contains( "Crosses must be specified when requiring a cross" ) );
        }

        [Test]
        public void ValidateRequirements_RequireCrossWhenTheSelectionCountMatches_ReturnsNoErrors()
        {
            var requirement = Requirement( 100 );
            requirement.RequireCross = true;
            requirement.RequiredCrossCount = 1;
            requirement.CrossesToComplete = new[] { new MinimalCrossDetail { Id = Guid.NewGuid(), Name = "Hope" } };

            var errors = this.validator.ValidateRequirements( new[] { requirement } );

            Assert.IsFalse( errors.Any() );
        }

        private static RankRequirementViewModel Requirement( int weight )
        {
            return new RankRequirementViewModel
            {
                ActionToComplete = "Do the work",
                Index = 0,
                Weight = weight
            };
        }
    }
}
