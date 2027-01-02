using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Data.Models.Ranks.Status;
using WarriorsGuild.Helpers.Filters;
using WarriorsGuild.Helpers.Utilities.Files;
using WarriorsGuild.Providers;
using WarriorsGuild.Ranks;
using WarriorsGuild.Ranks.Mappers;
using WarriorsGuild.Ranks.Models.Status;
using WarriorsGuild.Ranks.ViewModels;
using static IdentityServer4.IdentityServerConstants;

namespace WarriorsGuild.Areas.Ranks.Controllers
{
    [ApiController]
    [Route( "api/[controller]" )]
    [Authorize( LocalApi.PolicyName )]
    [IgnoreAntiforgeryToken]
    public class RankStatusController : ControllerBase
    {
        private UserManager<ApplicationUser> _userManager;
        private ILogger<RankStatusController> logger;
        private readonly IWebHostEnvironment environment;
        private readonly long _fileSizeLimit;

        public UserManager<ApplicationUser> UserManager
        {
            get { return _userManager; }
        }

        public IRanksProvider RanksProvider { get; }
        public IRankApprovalsProvider _rankApprovalsProvider { get; }
        public IRankStatusProvider _rankStatusProvider { get; }
        public IUserProvider _userProvider { get; }
        public IRecordCompletion RecordCompletionProcess { get; }
        private IMultipartFormReader _multipartFormReader { get; }
        public IRankMapper RankMapper { get; }

        public RankStatusController( IRanksProvider ranksProvider, UserManager<ApplicationUser> userManager,
                                    IUserProvider userProvider, IRecordCompletion recordCompletionProcess, IRankMapper rankMapper,
                                    ILogger<RankStatusController> logger,
                                    IWebHostEnvironment environment, IConfiguration config, IMultipartFormReader multipartFormReader,
                                    IRankApprovalsProvider rankApprovalsProvider, IRankStatusProvider rankStatusProvider )
        {
            RanksProvider = ranksProvider;
            _userManager = userManager;
            _userProvider = userProvider;
            RecordCompletionProcess = recordCompletionProcess;
            RankMapper = rankMapper;
            this.logger = logger;
            this.environment = environment;
            _fileSizeLimit = config.GetValue<long>( "FileSizeLimit" );
            _multipartFormReader = multipartFormReader;
            _rankApprovalsProvider = rankApprovalsProvider;
            _rankStatusProvider = rankStatusProvider;
        }

        [HttpGet]
        [Authorize( Policy = "MustBeSubscriber" )]
        public async Task<ActionResult<IEnumerable<RankStatus>>> GetRankStatus( CancellationToken cancellationToken )
        {
            return Ok( await _rankStatusProvider.RankStatuses( cancellationToken ) );
        }

        [Authorize( Policy = "MustBeSubscriber" )]
        [HttpGet( "{rankId}" )]
        public async Task<ActionResult<RankStatus>> GetRankStatuses( Guid rankId, CancellationToken cancellationToken )
        {
            var userIdForStatuses = _userProvider.GetUserIdForStatuses( User );
            var rankStatus = await _rankStatusProvider.GetStatusesAsync( rankId, userIdForStatuses, cancellationToken );
            if ( rankStatus == null )
            {
                return NotFound();
            }

            return Ok( rankStatus );
        }

        [HttpGet( "approvalsForRank/{rankId}/" )]
        [Authorize( Policy = "MustBeSubscriber" )]
        public async Task<ActionResult<IEnumerable<PendingApprovalDetail>>> GetApprovalsForRank( Guid rankId, CancellationToken cancellationToken )
        {
            var userIdForStatuses = _userProvider.GetUserIdForStatuses( User );
            var rankStatus = await _rankApprovalsProvider.AllApprovalsForRank( rankId, userIdForStatuses, cancellationToken );
            return Ok( rankStatus );
        }

        [Authorize( Policy = "MustBeSubscriber" )]
        [Authorize( Roles = "Warrior" )]
        [HttpPost( "RecordCompletion" )]
        public async Task<IActionResult> RecordCompletion( RankStatusUpdateModel rankToUpdate, CancellationToken cancellationToken )
        {
            if ( !ModelState.IsValid )
            {
                return BadRequest( new ValidationProblemDetails( ModelState ) );
            }
            var userIdForStatuses = _userProvider.GetMyUserId( User );

            //var userValidationResult = await _userProvider.ValidateUserId( userIdForStatuses, cancellationToken );

            //if ( !String.IsNullOrEmpty( userValidationResult ) )
            //{
            //    return BadRequest( userValidationResult );
            //}

            var status = await RecordCompletionProcess.RecordCompletionAsync( rankToUpdate, userIdForStatuses, cancellationToken );

            if ( status.Success )
            {
                return Ok();
            }
            else
            {
                return BadRequest( new ProblemDetails { Detail = status.Error, Status = StatusCodes.Status400BadRequest, Title = "Bad Request" } );
            }
        }

        [Authorize( Policy = "MustBeSubscriber" )]
        [Authorize( Roles = "Guardian" )]
        [HttpPost( "RecordCompletionAsGuardian" )]
        public async Task<IActionResult> RecordCompletionAsGuardian( RankStatusUpdateModel rankToUpdate, CancellationToken cancellationToken )
        {
            if ( !ModelState.IsValid )
            {
                return BadRequest( new ValidationProblemDetails( ModelState ) );
            }
            var userIdForStatuses = _userProvider.GetMyUserId( User );

            //var userValidationResult = await _userProvider.ValidateUserId( userIdForStatuses, cancellationToken );

            //if ( !String.IsNullOrEmpty( userValidationResult ) )
            //{
            //    return BadRequest( userValidationResult );
            //}

            var status = await RecordCompletionProcess.RecordCompletionAsync( rankToUpdate, userIdForStatuses, cancellationToken );
            await _rankApprovalsProvider.MarkGuardianReviewedAsync( status.Status, cancellationToken );

            if ( status.Success )
            {
                return Ok();
            }
            else
            {
                return BadRequest( new ProblemDetails { Detail = status.Error, Status = StatusCodes.Status400BadRequest, Title = "Bad Request" } );
            }
        }

        [Authorize( Policy = "MustBeSubscriber" )]
        [Authorize( Roles = "Warrior" )]
        [HttpPost( "ProofOfCompletion" )]
        [DisableFormValueModelBinding]
        public async Task<IActionResult> UploadProofOfCompletion( CancellationToken cancellationToken )
        {
            var userIdForStatuses = _userProvider.GetMyUserId( User );
            string? relativePath = null;
            var attachmentIds = new List<Guid>();
            var error = String.Empty;
            await _multipartFormReader.Read( Request, ModelState, new[] { ".png", ".jpg", ".gif", ".pdf" }, _fileSizeLimit, async requestData =>
            {
                var reqIdKey = requestData.FormData.Keys.Cast<String>().FirstOrDefault( s => s.StartsWith( "reqId" ) );
                var rankIdKey = requestData.FormData.Keys.Cast<String>().FirstOrDefault( s => s.StartsWith( "rankId" ) );
                var rankId = Guid.Parse( requestData.FormData[ rankIdKey ]! );
                var reqId = Guid.Parse( requestData.FormData[ reqIdKey ]! );
                attachmentIds = await RecordCompletionProcess.UploadAttachmentsForRankReq( rankId, reqId, requestData.FileData, userIdForStatuses, cancellationToken );
                var rankToUpdate = RankMapper.CreateRankStatusUpdateModel( rankId, reqId, new Guid[ 0 ], new Guid[ 0 ] );

                var status = await _rankStatusProvider.RecordCompletionAsync( rankToUpdate, userIdForStatuses, cancellationToken );

                if ( status.Success )
                {
                    logger.LogInformation( "Proof of Completion upload successful" );
                }
                else
                {
                    logger.LogInformation( "Proof of Completion upload failed" );
                    error = status.Error;
                }
            }, cancellationToken );
            //if ( !ModelState.IsValid )
            //{
            //    return BadRequest( new ValidationProblemDetails( ModelState ) );
            //}
            if ( error != String.Empty )
            {
                return BadRequest( new ProblemDetails { Detail = error, Status = StatusCodes.Status400BadRequest, Title = "Bad Request" } );
            }
            return Ok( attachmentIds );

        }


        // DELETE: api/Photos/5
        [HttpGet( "ProofOfCompletion/OneUseFileKey/{attachmentId}" )]
        [Authorize( Policy = "MustBeSubscriber" )]
        public async Task<ActionResult<Guid>> GetProofOfCompletionAttachmentOneUseFileKey( Guid attachmentId, CancellationToken cancellationToken )
        {
            try
            {
                var requestorUserId = _userProvider.GetMyUserId( User );
                var attachment = await _rankStatusProvider.GetProofOfCompletionAttachmentByIdAsync( attachmentId, cancellationToken );
                if ( attachment != null )
                {
                    if ( User.IsInRole( "Admin" ) || requestorUserId == attachment.UserId || await _userProvider.UserIsRelatedToWarrior( requestorUserId, attachment.UserId, cancellationToken ) )
                    {
                        var fileKey = Guid.NewGuid();
                        await _rankStatusProvider.SaveProofOfCompletionOneUseFileKeyAsync( attachmentId, fileKey, cancellationToken );
                        return Ok( fileKey );
                    }
                    else
                    {
                        return Unauthorized();
                    }
                }
                else
                {
                    return NotFound();
                }
            }
            catch ( Exception ex )
            {
                if ( !environment.IsDevelopment() )
                    logger.LogError( ex, "An unexpected error occurred and the Proof of Completion attachment was not retrieved" );
                return NotFound();
            }
        }


        // DELETE: api/Photos/5
        [AllowAnonymous]
        [HttpGet( "ProofOfCompletion/{oneUseFileKey}" )]
        public async Task<IActionResult> GetProofOfCompletionAttachment( Guid oneUseFileKey, CancellationToken cancellationToken )
        {
            try
            {
                var contentResult = await _rankStatusProvider.GetProofOfCompletionAsync( oneUseFileKey, cancellationToken );
                var fileResult = new PhysicalFileResult( contentResult.FilePath, contentResult.ContentType ) { FileDownloadName = contentResult.FileDownloadName };
                fileResult.FileDownloadName = contentResult.FileDownloadName;
                return fileResult;
            }
            catch ( Exception ex )
            {
                if ( !environment.IsDevelopment() )
                    logger.LogError( ex, "An unexpected error occurred and the Proof of Completion attachment was not retrieved", oneUseFileKey );
                return NotFound();
            }
        }

        [Authorize( Policy = "MustBeSubscriber" )]
        [Authorize( Roles = "Warrior" )]
        [HttpPost( "SubmitForApproval/{rankId}" )]
        public async Task<ActionResult> PostSubmitForPromotion( Guid rankId, CancellationToken cancellationToken )
        {
            if ( !ModelState.IsValid )
            {
                return BadRequest( new ValidationProblemDetails( ModelState ) );
            }
            var userIdForStatuses = _userProvider.GetMyUserId( User );

            //var userValidationResult = await _userProvider.ValidateUserId( userIdForStatuses, cancellationToken );

            //if ( !String.IsNullOrEmpty( userValidationResult ) )
            //{
            //    return BadRequest( userValidationResult );
            //}

            RecordCompletionResponse status = default!;
            status = await _rankApprovalsProvider.SubmitForApprovalAsync( rankId, userIdForStatuses, cancellationToken );

            if ( status.Success )
            {
                return Ok( status );
            }
            else
            {
                return BadRequest( new ProblemDetails { Detail = status.Error, Status = StatusCodes.Status400BadRequest, Title = "Bad Request" } );
            }
        }

        // POST: api/Rank/5
        [Authorize( Policy = "MustBeSubscriber" )]
        [HttpPost( "{approvalRecordId}/return" )]
        public async Task<ActionResult> PostReturn( Guid approvalRecordId, string? reason, CancellationToken cancellationToken )
        {
            var userIdForStatuses = _userProvider.GetMyUserId( User );

            if ( !ModelState.IsValid )
            {
                return BadRequest( new ValidationProblemDetails( ModelState ) );
            }
            if ( User.IsInRole( "Warrior" ) )
            {
                await _rankApprovalsProvider.RecallAsync( approvalRecordId, userIdForStatuses, cancellationToken );
                return NoContent();
            }

            var returned = await _rankApprovalsProvider.ReturnAsync( approvalRecordId, userIdForStatuses, reason, cancellationToken );
            if ( !returned )
            {
                return BadRequest( new ProblemDetails { Detail = "Invalid user id.", Status = StatusCodes.Status400BadRequest, Title = "Bad Request" } );
            }

            return NoContent();
        }

        [Authorize( Policy = "MustBeSubscriber" )]
        [HttpGet( "PendingApproval" )]
        public async Task<ActionResult<PendingApprovalDetail>> GetPendingApproval( CancellationToken cancellationToken )
        {
            var userIdForStatuses = _userProvider.GetUserIdForStatuses( User );
            var myUserId = _userProvider.GetMyUserId( User );
            if ( User.IsInRole( "Guardian" ) && myUserId != userIdForStatuses && !(await _userProvider.UserIsRelatedToWarrior( myUserId, userIdForStatuses, cancellationToken )) )
            {
                return BadRequest( new ProblemDetails { Detail = "Invalid user id.", Status = StatusCodes.Status400BadRequest, Title = "Bad Request" } );
            }
            else if ( User.IsInRole( "Warrior" ) && myUserId != userIdForStatuses )
            {
                return BadRequest( new ProblemDetails { Detail = "Invalid user id.", Status = StatusCodes.Status400BadRequest, Title = "Bad Request" } );
            }

            var pendingApprovals = await _rankApprovalsProvider.GetPendingApprovalsAsync( userIdForStatuses, cancellationToken );

            return Ok( pendingApprovals.FirstOrDefault() );
        }

        [HttpPost( "{approvalRecordId}/ApproveProgress" )]
        [Authorize( Policy = "MustBeSubscriber" )]
        [Authorize( Roles = "Guardian" )]
        public async Task<ActionResult> ApproveProgress( Guid approvalRecordId, CancellationToken cancellationToken )
        {
            if ( !ModelState.IsValid )
            {
                return BadRequest( new ValidationProblemDetails( ModelState ) );
            }

            var myUserId = _userProvider.GetMyUserId( User );
            //var userValidationResult = await _userProvider.ValidateUserId( myUserId, cancellationToken );

            //if ( !String.IsNullOrEmpty( userValidationResult ) )
            //{
            //    return BadRequest( userValidationResult );
            //}

            var status = await _rankApprovalsProvider.ApproveProgressAsync( approvalRecordId, myUserId, cancellationToken );

            if ( status.Success )
            {
                return Ok();
            }
            else
            {
                return BadRequest( new ProblemDetails { Detail = status.Error, Status = StatusCodes.Status400BadRequest, Title = "Bad Request" } );
            }
        }

        // POST: api/RankStatus
        [HttpPost]
        [Authorize( Policy = "MustBeSubscriber" )]
        public async Task<ActionResult<RankStatus>> PostRankStatus( RankStatus rankStatus, CancellationToken cancellationToken )
        {
            if ( !ModelState.IsValid )
            {
                return BadRequest( new ValidationProblemDetails( ModelState ) );
            }

            rankStatus.UserId = _userProvider.GetUserIdForStatuses( User );
            rankStatus.GuardianCompleted = null;
            var updatedStatus = await _rankStatusProvider.PostRankStatusAsync( rankStatus, cancellationToken );

            return CreatedAtRoute( "DefaultApi", new { id = updatedStatus.Id }, updatedStatus );
        }

        // DELETE: api/RankStatus/5
        [HttpDelete]
        [Authorize( Policy = "MustBeSubscriber" )]
        public async Task<ActionResult> DeleteRankStatus( RankStatusUpdateModel rankToUpdate, CancellationToken cancellationToken )
        {
            if ( !ModelState.IsValid )
            {
                return BadRequest( new ValidationProblemDetails( ModelState ) );
            }

            var userIdForStatuses = _userProvider.GetMyUserId( User );

            //var userValidationResult = await _userProvider.ValidateUserId( userIdForStatuses, cancellationToken );

            //if ( !String.IsNullOrEmpty( userValidationResult ) )
            //{
            //    return BadRequest( userValidationResult );
            //}

            var status = await _rankStatusProvider.DeleteRankStatusAsync( rankToUpdate, userIdForStatuses, cancellationToken );

            if ( status.Success )
            {
                return Ok();
            }
            else
            {
                return BadRequest( new ProblemDetails { Detail = status.Error, Status = StatusCodes.Status400BadRequest, Title = "Bad Request" } );
            }
        }
    }
}