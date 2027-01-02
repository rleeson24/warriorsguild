using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WarriorsGuild.DataAccess;
using WarriorsGuild.DataAccess.Models;
using WarriorsGuild.Email;
using WarriorsGuild.Helpers.Utilities;
using WarriorsGuild.Providers;
using static IdentityServer4.IdentityServerConstants;

namespace WarriorsGuild.Areas.Products.Controllers
{
    [ApiController]
    [Route( "api/[controller]" )]
    [Authorize( LocalApi.PolicyName )]
    [IgnoreAntiforgeryToken]
    public class ProductController : ControllerBase
    {
        private readonly IMailingListProvider _mailingListProvider;
        private readonly IAccountRepository _accountRepository;
        private readonly IQueryableExecutor _queries;
        private readonly IUnitOfWork _uow;
        private readonly IDateTimeProvider _dateTimeProvider;

        private readonly IEmailValidator _emailValidator;
        private readonly IEmailProvider EmailProvider;
        private IUserProvider _userProvider;

        public ProductController( IMailingListProvider mailingListProvider, IAccountRepository accountRepository, IQueryableExecutor queries, IUnitOfWork uow, IDateTimeProvider dateTimeProvider, IEmailValidator emailValidator, IEmailProvider emailProvider, IUserProvider userProvider )
        {
            _mailingListProvider = mailingListProvider;
            _accountRepository = accountRepository;
            _queries = queries;
            _uow = uow;
            _dateTimeProvider = dateTimeProvider;
            _emailValidator = emailValidator;
            EmailProvider = emailProvider;
            _userProvider = userProvider;
        }

        [HttpDelete]
        public async Task<ActionResult> Delete( string emailAddress, CancellationToken cancellationToken )
        {
            await _mailingListProvider.Unsubscribe( emailAddress, cancellationToken );
            return Ok();
        }

        [HttpPost( "Invite" )]
        public async Task<ActionResult> Invite( string emailAddress, CancellationToken cancellationToken )
        {
            var myUserId = _userProvider.GetMyUserId( User );
            if ( !_emailValidator.IsValidEmail( emailAddress ) )
            {
                return BadRequest( new ProblemDetails { Detail = "Email address is not in a valid format", Status = StatusCodes.Status400BadRequest, Title = "Bad Request" } );
            }
            if ( await _queries.AnyAsync( _accountRepository.InvitedEmailAddresses.Where( e => e.EmailAddress.ToLower() == emailAddress.ToLower() ), cancellationToken ) )
            {
                return Conflict();
            }
            var registerUrl = String.Format( "{0}://{1}{2}", Request.Scheme, Request.Host, Url.Content( "~/Account/Register" ) );
            await EmailProvider.SendAsync( "How exciting!!!", @"Step #1  Please visit https://warriorsguildtest.azurewebsites.net/Account/Register to register your account.

Step #2  Check us out on Facebook, like our page, and join our ""beta trial"" private group https://www.facebook.com/groups/834717263852542.

Step #3  Head over to YouTube and subscribe to our channel https://www.youtube.com/channel/UCRVm4nyzYf-IZOj574pqbdg.

Questions: Reach out via Facebook Messenger or shoot us an email at beta@warriorsguild.com with any questions or issues.

Resources:
-Intro Video Link: https://youtu.be/0Xlju4kjeGw", emailAddress.ToLower(), EmailView.Invite, cancellationToken );
            _accountRepository.AddInvite( new InvitedEmailAddress() { EmailAddress = emailAddress, InvitedBy = myUserId, InvitedAt = _dateTimeProvider.GetCurrentDateTime() } );
            await _uow.SaveChangesAsync( cancellationToken );
            return Ok();
        }
    }
}
