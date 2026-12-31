using Moq;
using NUnit.Framework;
using System;
using System.Security.Claims;
using WarriorsGuild.DataAccess;
using WarriorsGuild.Helpers.Utilities;
using WarriorsGuild.Providers;

namespace WarriorsGuild.Tests.Providers
{
    [TestFixture]
    public class UserProviderTests
    {
        private MockRepository mockRepository;
        private Mock<IAccountRepository> mockAccountRepository;
        private Mock<IQueryableExecutor> mockQueries;
        private Mock<ISessionManager> mockSessionManager;

        [SetUp]
        public void SetUp()
        {
            this.mockRepository = new MockRepository( MockBehavior.Strict );
            this.mockAccountRepository = this.mockRepository.Create<IAccountRepository>();
            this.mockQueries = this.mockRepository.Create<IQueryableExecutor>();
            this.mockSessionManager = this.mockRepository.Create<ISessionManager>();
        }

        [TearDown]
        public void TearDown()
        {
            this.mockRepository.VerifyAll();
        }

        private UserProvider CreateProvider()
        {
            return new UserProvider( this.mockAccountRepository.Object, this.mockQueries.Object, this.mockSessionManager.Object );
        }

        private ClaimsPrincipal CreateUser( Guid userId, string role )
        {
            return new ClaimsPrincipal( new ClaimsIdentity( new[]
            {
                new Claim( "sub", userId.ToString() ),
                new Claim( ClaimTypes.Role, role )
            }, "test" ) );
        }

        [Test]
        public void GetUserIdForStatuses_Warrior_ReturnsSubWithoutReadingSession()
        {
            var userId = Guid.NewGuid();
            var unitUnderTest = this.CreateProvider();

            var result = unitUnderTest.GetUserIdForStatuses( this.CreateUser( userId, "Warrior" ) );

            Assert.AreEqual( userId, result );
        }

        [Test]
        public void GetUserIdForStatuses_GuardianWithSessionWarrior_ReturnsSessionUserId()
        {
            var guardianId = Guid.NewGuid();
            var warriorId = Guid.NewGuid();
            var unitUnderTest = this.CreateProvider();
            mockSessionManager.Setup( m => m.UserIdForStatuses ).Returns( warriorId.ToString() );

            var result = unitUnderTest.GetUserIdForStatuses( this.CreateUser( guardianId, "Guardian" ) );

            Assert.AreEqual( warriorId, result );
        }

        [Test]
        public void GetUserIdForStatuses_GuardianWithoutSessionWarrior_ReturnsSub()
        {
            var guardianId = Guid.NewGuid();
            var unitUnderTest = this.CreateProvider();
            mockSessionManager.Setup( m => m.UserIdForStatuses ).Returns( (string)null );

            var result = unitUnderTest.GetUserIdForStatuses( this.CreateUser( guardianId, "Guardian" ) );

            Assert.AreEqual( guardianId, result );
        }
    }
}
