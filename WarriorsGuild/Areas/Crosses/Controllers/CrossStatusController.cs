using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WarriorsGuild.Crosses;
using WarriorsGuild.Crosses.Crosses.Status;
using WarriorsGuild.Crosses.Models;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Helpers.Utilities;
using WarriorsGuild.Providers;
using static IdentityServer4.IdentityServerConstants;

namespace WarriorsGuild.Areas.Crosses.Controllers
{
    [Route( "api/[controller]" )]
    [ApiController]
    [Authorize( LocalApi.PolicyName )]
    [IgnoreAntiforgeryToken]
    public class CrossStatusController : ControllerBase
    {
        private ICrossProvider CrossProvider { get; }
        private UserManager<ApplicationUser> _userManager;
        private readonly SessionManager sessionManager;
        private readonly ILogger<CrossStatusController> _logger;
        private readonly IUserProvider _userProvider;

        public UserManager<ApplicationUser> UserManager
        {
            get { return _userManager; }
        }

        public CrossStatusController( ICrossProvider crossProvider, UserManager<ApplicationUser> userManager,
                                    SessionManager sessionManager, ILogger<CrossStatusController> logger, IUserProvider userProvider )
        {
            CrossProvider = crossProvider;
            _userManager = userManager;
            this.sessionManager = sessionManager;
            this._logger = logger;
            _userProvider = userProvider;
        }

        // POST: api/Rings/5
        [HttpPost( "{id}/complete" )]
        public async Task<ActionResult> PostComplete( Guid id, CrossAnswerViewModel[] answers, CancellationToken cancellationToken )
        {
            var userIdForStatuses = _userProvider.GetUserIdForStatuses( User );

            if ( !ModelState.IsValid )
            {
                return BadRequest( new ValidationProblemDetails( ModelState ) );
            }
            if ( answers.Any( a => String.IsNullOrWhiteSpace( a.Answer ) ) )
            {
                return BadRequest( new ProblemDetails { Detail = "You must answer all questions before you can complete the cross", Status = StatusCodes.Status400BadRequest, Title = "Bad Request" } );
            }

            var result = await CrossProvider.CompleteAsync( id, userIdForStatuses, answers, cancellationToken );
            if ( result == null )
            {
                return BadRequest( new ProblemDetails { Detail = "The cross cannot be completed until its days are approved.", Status = StatusCodes.Status400BadRequest, Title = "Bad Request" } );
            }

            return Created( String.Empty, result );
        }

        // POST: api/Rings/5
        [HttpPost( "{id}/day/{dayId}/complete" )]
        public async Task<ActionResult> PostCompleteDay( Guid id, Guid dayId, CrossAnswerViewModel[] answers, CancellationToken cancellationToken )
        {
            var userIdForStatuses = _userProvider.GetUserIdForStatuses( User );

            if ( !ModelState.IsValid )
            {
                return BadRequest( new ValidationProblemDetails( ModelState ) );
            }
            if ( answers.Any( a => String.IsNullOrWhiteSpace( a.Answer ) ) )
            {
                return BadRequest( new ProblemDetails { Detail = "You must answer all questions before you can complete the cross", Status = StatusCodes.Status400BadRequest, Title = "Bad Request" } );
            }

            await CrossProvider.CompleteDayAsync( id, userIdForStatuses, answers, dayId, cancellationToken );

            return NoContent();
        }

        [Authorize( Policy = "MustBeSubscriber" )]
        [Authorize( Roles = "Guardian" )]
        [HttpPost( "{id}/return" )]
        public async Task<ActionResult> PostReturn( Guid id, string? userReason, CancellationToken cancellationToken )
        {
            var myUserId = _userProvider.GetMyUserId( User );
            var userIdForStatuses = _userProvider.GetUserIdForStatuses( User );

            if ( !ModelState.IsValid )
            {
                return BadRequest( new ValidationProblemDetails( ModelState ) );
            }
            if ( !await _userProvider.UserIsRelatedToWarrior( myUserId, userIdForStatuses, cancellationToken ) )
            {
                return BadRequest( new ProblemDetails { Detail = "Invalid user id.", Status = StatusCodes.Status400BadRequest, Title = "Bad Request" } );
            }

            var returned = await CrossProvider.ReturnAsync( id, userIdForStatuses, userReason, cancellationToken );
            if ( !returned )
            {
                return BadRequest( new ProblemDetails { Detail = "There is no approved cross to return.", Status = StatusCodes.Status400BadRequest, Title = "Bad Request" } );
            }

            return NoContent();
        }

        [Authorize( Policy = "MustBeSubscriber" )]
        [Authorize( Roles = "Guardian" )]
        [HttpPost( "{crossId}/day/{dayId}/return" )]
        public async Task<ActionResult> PostReturn( Guid crossId, Guid dayId, string? userReason, CancellationToken cancellationToken )
        {
            var myUserId = _userProvider.GetMyUserId( User );
            var userIdForStatuses = _userProvider.GetUserIdForStatuses( User );

            if ( !ModelState.IsValid )
            {
                return BadRequest( new ValidationProblemDetails( ModelState ) );
            }
            if ( !await _userProvider.UserIsRelatedToWarrior( myUserId, userIdForStatuses, cancellationToken ) )
            {
                return BadRequest( new ProblemDetails { Detail = "Invalid user id.", Status = StatusCodes.Status400BadRequest, Title = "Bad Request" } );
            }

            var returned = await CrossProvider.ReturnDay( crossId, dayId, userIdForStatuses, userReason, cancellationToken );
            if ( !returned )
            {
                return BadRequest( new ProblemDetails { Detail = "There is no approved day to return.", Status = StatusCodes.Status400BadRequest, Title = "Bad Request" } );
            }

            return NoContent();
        }

        [Authorize( Policy = "MustBeSubscriber" )]
        [Authorize( Roles = "Guardian" )]
        [HttpPost( "{approvalRecordId}/confirmComplete" )]
        public async Task<ActionResult> PostConfirm( Int32 approvalRecordId, CancellationToken cancellationToken )
        {
            var myUserId = _userProvider.GetMyUserId( User );

            if ( !ModelState.IsValid )
            {
                return BadRequest( new ValidationProblemDetails( ModelState ) );
            }

            var approval = await CrossProvider.GetApprovalByIdAsync( approvalRecordId, cancellationToken );
            if ( approval == null )
            {
                return NotFound();
            }
            if ( !await _userProvider.UserIsRelatedToWarrior( myUserId, approval.UserId, cancellationToken ) )
            {
                return BadRequest( new ProblemDetails { Detail = "Invalid user id.", Status = StatusCodes.Status400BadRequest, Title = "Bad Request" } );
            }

            await CrossProvider.ConfirmCompleteAsync( approvalRecordId, approval.UserId, cancellationToken );

            return NoContent();
        }

        [HttpGet( "PendingApprovalsByCross/{crossId}" )]
        public async Task<ActionResult<IEnumerable<PendingApprovalDetail>>> GetPendingApprovalsByCross( Guid crossId, CancellationToken cancellationToken )
        {
            if ( !ModelState.IsValid )
            {
                return BadRequest( new ValidationProblemDetails( ModelState ) );
            }
            var userIdForStatuses = _userProvider.GetUserIdForStatuses( User );

            var pendingApprovals = await CrossProvider.GetPendingApprovalsByCrossAsync( crossId, userIdForStatuses, cancellationToken );

            return Ok( pendingApprovals );
        }
    }
}
