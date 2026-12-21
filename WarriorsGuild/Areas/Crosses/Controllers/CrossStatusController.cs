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
                return BadRequest( ModelState );
            }
            if ( answers.Any( a => String.IsNullOrWhiteSpace( a.Answer ) ) )
            {
                return BadRequest( "You must answer all questions before you can complete the cross" );
            }

            var result = await CrossProvider.CompleteAsync( id, userIdForStatuses, answers, cancellationToken );
            if ( result == null )
            {
                return BadRequest( "The cross cannot be completed until its days are approved." );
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
                return BadRequest( ModelState );
            }
            if ( answers.Any( a => String.IsNullOrWhiteSpace( a.Answer ) ) )
            {
                return BadRequest( "You must answer all questions before you can complete the cross" );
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
                return BadRequest( ModelState );
            }
            if ( !await _userProvider.UserIsRelatedToWarrior( myUserId, userIdForStatuses, cancellationToken ) )
            {
                return BadRequest( "Invalid user id." );
            }

            var returned = await CrossProvider.ReturnAsync( id, userIdForStatuses, userReason, cancellationToken );
            if ( !returned )
            {
                return BadRequest( "There is no approved cross to return." );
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
                return BadRequest( ModelState );
            }
            if ( !await _userProvider.UserIsRelatedToWarrior( myUserId, userIdForStatuses, cancellationToken ) )
            {
                return BadRequest( "Invalid user id." );
            }

            var returned = await CrossProvider.ReturnDay( crossId, dayId, userIdForStatuses, userReason, cancellationToken );
            if ( !returned )
            {
                return BadRequest( "There is no approved day to return." );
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
                return BadRequest( ModelState );
            }

            var approval = await CrossProvider.GetApprovalByIdAsync( approvalRecordId, cancellationToken );
            if ( approval == null )
            {
                return NotFound();
            }
            if ( !await _userProvider.UserIsRelatedToWarrior( myUserId, approval.UserId, cancellationToken ) )
            {
                return BadRequest( "Invalid user id." );
            }

            await CrossProvider.ConfirmCompleteAsync( approvalRecordId, approval.UserId, cancellationToken );

            return NoContent();
        }

        [HttpGet( "PendingApprovals/{userId}" )]
        public async Task<ActionResult<IEnumerable<PendingApprovalDetail>>> GetPendingApprovals( Guid userId, CancellationToken cancellationToken )
        {
            if ( !ModelState.IsValid )
            {
                return BadRequest( ModelState );
            }
            var myUserId = _userProvider.GetMyUserId( User );

            if ( !(await _userProvider.UserIsRelatedToWarrior( myUserId, userId, cancellationToken )) )
            {
                return BadRequest( "Invalid user id." );
            }

            var pendingApprovals = await CrossProvider.GetPendingApprovalsAsync( userId, cancellationToken );

            return Ok( pendingApprovals );
        }

        [HttpGet( "PendingApprovalsByCross/{crossId}" )]
        public async Task<ActionResult<IEnumerable<PendingApprovalDetail>>> GetPendingApprovalsByCross( Guid crossId, CancellationToken cancellationToken )
        {
            if ( !ModelState.IsValid )
            {
                return BadRequest( ModelState );
            }
            var userIdForStatuses = _userProvider.GetUserIdForStatuses( User );

            var pendingApprovals = await CrossProvider.GetPendingApprovalsByCrossAsync( crossId, userIdForStatuses, cancellationToken );

            return Ok( pendingApprovals );
        }
    }
}
