using NUnit.Framework;
using System.Linq;
using WarriorsGuild.Data.Models.Rings;
using WarriorsGuild.Rings;

namespace WarriorsGuild.Tests.Rings
{
    [TestFixture]
    public class RingValidatorTests
    {
        private RingValidator validator;

        [SetUp]
        public void SetUp()
        {
            this.validator = new RingValidator();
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

        private static RingRequirement Requirement( int weight )
        {
            return new RingRequirement
            {
                ActionToComplete = "Do the work",
                Index = 0,
                Weight = weight
            };
        }
    }
}
