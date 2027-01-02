using AutoFixture;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;
using System;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Areas.Products;
using WarriorsGuild.Areas.Products.Controllers;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Models;
using WarriorsGuild.Providers;

namespace WarriorsGuild.Tests.Areas.Products.Controllers
{
    [TestFixture]
    public class MailingListEntriesControllerTests
    {
        protected Fixture _fixture = new Fixture();
        private MockRepository mockRepository;
        private Mock<IMailingListProvider> mockMailingListProvider;

        [SetUp]
        public void SetUp()
        {
            this.mockRepository = new MockRepository( MockBehavior.Strict );
        }

        [TearDown]
        public void TearDown()
        {
            this.mockRepository.VerifyAll();
        }

        private MailingListEntriesController CreateMailingListEntriesController()
        {
            this.mockMailingListProvider = this.mockRepository.Create<IMailingListProvider>();

            return new MailingListEntriesController(
                this.mockMailingListProvider.Object );
        }

        [Test]
        public async Task GetMailingList_Returns_the_result_from_Provider_GetMailingList()
        {
            // Arrange
            var unitUnderTest = CreateMailingListEntriesController();

            var mailingList = new MailingListEntry[]
                {
                   _fixture.Build<MailingListEntry>().Create(),
                   _fixture.Build<MailingListEntry>().Create(),
                   _fixture.Build<MailingListEntry>().Create()
                };
            mockMailingListProvider.Setup( m => m.GetMailingList( It.IsAny<CancellationToken>() ) ).ReturnsAsync( mailingList );

            // Act
            var result = await unitUnderTest.GetMailingList( CancellationToken.None );
            var contentResult = result.Result as OkObjectResult;

            // Assert
            Assert.AreEqual( mailingList, contentResult.Value );
        }

        [Test]
        public async Task GetMailingListEntry_When_provider_returns_null_Returns_NotFound()
        {
            // Arrange
            var unitUnderTest = CreateMailingListEntriesController();
            string id = "asd";
            mockMailingListProvider.Setup( m => m.GetMailingListEntry( id, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( default( MailingListEntry ) ) );

            // Act
            var result = await unitUnderTest.GetMailingListEntry( id, CancellationToken.None );

            // Assert
            Assert.IsInstanceOf<NotFoundResult>( result.Result );
        }

        [Test]
        public async Task GetMailingListEntry_When_provider_returns_not_null_Returns_Ok()
        {
            // Arrange
            var unitUnderTest = CreateMailingListEntriesController();
            string id = "asd";

            var mailingListEntry = _fixture.Build<MailingListEntry>().Create();
            mockMailingListProvider.Setup( m => m.GetMailingListEntry( id, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( mailingListEntry ) );

            // Act
            var result = await unitUnderTest.GetMailingListEntry( id, CancellationToken.None );
            var contentResult = result.Result as OkObjectResult;
            // Assert
            Assert.AreSame( mailingListEntry, contentResult.Value );
        }

        [Test]
        public async Task PutMailingListEntry_Given_a_model_error_Returns_BadRequest()
        {
            // Arrange
            var unitUnderTest = CreateMailingListEntriesController();
            unitUnderTest.ModelState.AddModelError( "EmailAddress", "sdfasd" );
            string id = "dsafasd";

            var mailingListEntry = _fixture.Build<MailingListEntry>().Create();

            // Act
            var result = await unitUnderTest.PutMailingListEntry(
                id,
                mailingListEntry, CancellationToken.None );

            // Assert
            Assert.IsInstanceOf<BadRequestObjectResult>( result );
        }

        [Test]
        public async Task PutMailingListEntry_Given_id_does_not_match_email_Returns_BadRequest()
        {
            // Arrange
            var unitUnderTest = CreateMailingListEntriesController();
            string id = "dsafasd";

            var mailingListEntry = _fixture.Build<MailingListEntry>().Create();

            // Act
            var result = await unitUnderTest.PutMailingListEntry(
                id,
                mailingListEntry, CancellationToken.None );

            // Assert
            Assert.AreEqual( StatusCodes.Status400BadRequest, ( result as ObjectResult ).StatusCode );
            Assert.AreEqual( "The id does not match the mailing list entry.", ( ( result as ObjectResult ).Value as ProblemDetails ).Detail );
        }

        [Test]
        public async Task PutMailingListEntry_Given_a_conflict_exception_raised_from_Provider_Returns_Conflict()
        {
            // Arrange
            var unitUnderTest = CreateMailingListEntriesController();

            var mailingListEntry = _fixture.Build<MailingListEntry>().Create();
            string id = mailingListEntry.EmailAddress;
            mockMailingListProvider.Setup( m => m.PutMailingListEntry( id, mailingListEntry, It.IsAny<CancellationToken>() ) ).Throws<ConflictException>();

            // Act
            var result = await unitUnderTest.PutMailingListEntry(
                id,
                mailingListEntry, CancellationToken.None );

            // Assert
            Assert.IsInstanceOf( typeof( ConflictResult ), result );
        }

        [Test]
        public async Task PutMailingListEntry_Given_successful_process_Returns_NoContent()
        {
            // Arrange
            var unitUnderTest = CreateMailingListEntriesController();

            var mailingListEntry = _fixture.Build<MailingListEntry>().Create();
            string id = mailingListEntry.EmailAddress;
            var savedEntry = _fixture.Build<MailingListEntry>().Create();
            mockMailingListProvider.Setup( m => m.PutMailingListEntry( id, mailingListEntry, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( savedEntry ) );

            // Act
            var result = await unitUnderTest.PutMailingListEntry(
                id,
                mailingListEntry, CancellationToken.None );

            // Assert
            Assert.IsInstanceOf<NoContentResult>( result );
            Assert.AreEqual( (result as StatusCodeResult).StatusCode, (int)System.Net.HttpStatusCode.NoContent );
        }

        [Test]
        public async Task PostMailingListEntry_Given_a_model_error_Returns_BadRequest()
        {
            // Arrange
            var unitUnderTest = CreateMailingListEntriesController();
            unitUnderTest.ModelState.AddModelError( "EmailAddress", "sdfasd" );

            var mailingListEntry = _fixture.Build<MailingListEntry>().Create();

            // Act
            var result = await unitUnderTest.PostMailingListEntry( mailingListEntry, CancellationToken.None );

            // Assert
            Assert.IsInstanceOf<BadRequestObjectResult>( result.Result );
        }

        [Test]
        public async Task PostMailingListEntry_Given_a_conflict_exception_raised_from_Provider_Returns_Conflict()
        {
            // Arrange
            var unitUnderTest = CreateMailingListEntriesController();

            var mailingListEntry = _fixture.Build<MailingListEntry>().Create();
            string id = mailingListEntry.EmailAddress;
            mockMailingListProvider.Setup( m => m.PostMailingListEntry( mailingListEntry, It.IsAny<CancellationToken>() ) ).Throws<ConflictException>();

            // Act
            var result = await unitUnderTest.PostMailingListEntry( mailingListEntry, CancellationToken.None );

            // Assert
            Assert.IsInstanceOf<ConflictResult>( result.Result );
        }

        [Test]
        public async Task PostMailingListEntry_Given_successful_process_Returns_CreatedAtRoute()
        {
            // Arrange
            var unitUnderTest = CreateMailingListEntriesController();

            var mailingListEntry = _fixture.Build<MailingListEntry>().Create();
            var savedEntry = _fixture.Build<MailingListEntry>().Create();
            mockMailingListProvider.Setup( m => m.PostMailingListEntry( mailingListEntry, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( savedEntry ) );

            // Act
            var result = await unitUnderTest.PostMailingListEntry( mailingListEntry, CancellationToken.None );
            var contentResult = result.Result as CreatedAtRouteResult;

            // Assert
            Assert.AreSame( savedEntry, contentResult.Value );
            //Assert.True( contentResult.RouteValues.Contains( rv => rv.Key == "id" && rv.Value == mailingListEntry.EmailAddress ) );
        }

        [Test]
        public async Task DeleteMailingListEntry_When_the_entry_does_not_exist_Returns_NotFound()
        {
            // Arrange
            var unitUnderTest = CreateMailingListEntriesController();
            string id = "asdfds";
            mockMailingListProvider.Setup( m => m.GetMailingListEntry( id, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( default( MailingListEntry ) ) );

            // Act
            var result = await unitUnderTest.DeleteMailingListEntry( id, CancellationToken.None );

            // Assert
            Assert.IsInstanceOf<NotFoundResult>( result.Result );
        }

        [Test]
        public async Task DeleteMailingListEntry_When_the_entry_exists_Calls_to_delete_and_returns_Ok()
        {
            // Arrange
            var unitUnderTest = CreateMailingListEntriesController();
            string id = "asdfds";

            var entry = _fixture.Build<MailingListEntry>().Create();
            mockMailingListProvider.Setup( m => m.GetMailingListEntry( id, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( entry ) );
            mockMailingListProvider.Setup( m => m.DeleteMailingListEntry( entry, It.IsAny<CancellationToken>() ) ).Returns( Task.CompletedTask );

            // Act
            var result = await unitUnderTest.DeleteMailingListEntry( id, It.IsAny<CancellationToken>() );

            // Assert
            Assert.IsInstanceOf<OkResult>( result.Result );
            mockMailingListProvider.Verify( m => m.DeleteMailingListEntry( entry, It.IsAny<CancellationToken>() ), Times.Once() );
            mockMailingListProvider.Verify( m => m.DeleteMailingListEntry( It.IsAny<MailingListEntry>(), It.IsAny<CancellationToken>() ), Times.Once() );
        }

        [Test]
        public async Task PostFreeReportRequest_Given_a_mailing_list_entry_is_found_and_FreeReportSent_is_true_The_result_should_be_a_ConflictResponse()
        {
            // Arrange
            var unitUnderTest = CreateMailingListEntriesController();
            string emailAddress = "asdfsd";

            var entry = _fixture.Build<MailingListEntry>().Create();
            entry.FreeReportSent = true;
            mockMailingListProvider.Setup( m => m.GetMailingListEntryByEmail( emailAddress, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( entry ) );

            // Act
            var result = await unitUnderTest.PostFreeReportRequest(
                emailAddress, CancellationToken.None );

            // Assert
            Assert.IsInstanceOf( typeof( ConflictResult ), result );
        }

        [Test]
        public async Task PostFreeReportRequest_Given_a_mailing_list_entry_is_found_but_the_FreeReportSent_is_False_The_report_should_be_sent()
        {
            // Arrange
            var unitUnderTest = CreateMailingListEntriesController();
            string emailAddress = "asdfsd";

            var entry = _fixture.Build<MailingListEntry>().Create();
            var frResponse = _fixture.Build<PostFreeReportResponse>().Create();
            entry.FreeReportSent = false;
            mockMailingListProvider.Setup( m => m.GetMailingListEntryByEmail( emailAddress, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( entry ) );
            mockMailingListProvider.Setup( m => m.PostFreeReportRequest( entry, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( frResponse ) );

            // Act
            var result = await unitUnderTest.PostFreeReportRequest(
                emailAddress, CancellationToken.None );

            // Assert
            Assert.IsInstanceOf( typeof( OkResult ), result );
            mockMailingListProvider.Verify( m => m.PostFreeReportRequest( It.IsAny<String>(), It.IsAny<CancellationToken>() ), Times.Never() );
        }

        [Test]
        public async Task PostFreeReportRequest_Given_a_mailing_list_entry_is_not_found_The_report_should_be_sent()
        {
            // Arrange
            var unitUnderTest = CreateMailingListEntriesController();
            string emailAddress = "asdfsd";

            var frResponse = _fixture.Build<PostFreeReportResponse>().Create();
            mockMailingListProvider.Setup( m => m.GetMailingListEntryByEmail( emailAddress, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( default( MailingListEntry ) ) );
            mockMailingListProvider.Setup( m => m.PostFreeReportRequest( emailAddress, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( frResponse ) );

            // Act
            var result = await unitUnderTest.PostFreeReportRequest(
                emailAddress, CancellationToken.None );

            // Assert
            Assert.IsInstanceOf( typeof( OkResult ), result );
            mockMailingListProvider.Verify( m => m.PostFreeReportRequest( It.IsAny<MailingListEntry>(), It.IsAny<CancellationToken>() ), Times.Never() );
        }

        [Test]
        public async Task PostFreeReportRequest_Given_a_mailing_list_entry_is_not_found_and_the_emailAddress_is_malformed_A_BadRequestResult_should_be_returned()
        {
            // Arrange
            var unitUnderTest = CreateMailingListEntriesController();
            string emailAddress = "asdfsd";

            var frResponse = _fixture.Build<PostFreeReportResponse>().Create();
            mockMailingListProvider.Setup( m => m.GetMailingListEntryByEmail( emailAddress, It.IsAny<CancellationToken>() ) ).Returns( Task.FromResult( default( MailingListEntry ) ) );
            mockMailingListProvider.Setup( m => m.PostFreeReportRequest( emailAddress, It.IsAny<CancellationToken>() ) ).Throws<FormatException>();

            // Act
            var result = await unitUnderTest.PostFreeReportRequest(
                emailAddress, CancellationToken.None );

            // Assert
            Assert.AreEqual( StatusCodes.Status400BadRequest, ( result as ObjectResult ).StatusCode );
            Assert.AreEqual( "Please enter an email address in a valid format!", ( ( result as ObjectResult ).Value as ProblemDetails ).Detail );
            mockMailingListProvider.Verify( m => m.PostFreeReportRequest( It.IsAny<MailingListEntry>(), It.IsAny<CancellationToken>() ), Times.Never() );
        }

        [Test]
        public async Task Unsubscribe_Given_deleted_Returns_Ok()
        {
            // Arrange
            var unitUnderTest = CreateMailingListEntriesController();
            string emailAddress = "dasfd";
            mockMailingListProvider.Setup( m => m.Unsubscribe( emailAddress, It.IsAny<CancellationToken>() ) ).Returns( Task.CompletedTask );

            // Act
            var result = await unitUnderTest.Unsubscribe( emailAddress, It.IsAny<CancellationToken>() );

            // Assert
            Assert.IsInstanceOf( typeof( OkResult ), result );
            mockMailingListProvider.Verify( m => m.Unsubscribe( emailAddress, It.IsAny<CancellationToken>() ), Times.Once() );
            mockMailingListProvider.Verify( m => m.Unsubscribe( It.IsAny<String>(), It.IsAny<CancellationToken>() ), Times.Once() );

        }
    }
}
