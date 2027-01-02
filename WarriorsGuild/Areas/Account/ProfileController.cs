using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Data.Models.Account;
using WarriorsGuild.DataAccess;
using WarriorsGuild.Email;
using WarriorsGuild.Helpers.Filters;
using WarriorsGuild.Helpers.Utilities;
using WarriorsGuild.Helpers.Utilities.Files;
using WarriorsGuild.Models;
using WarriorsGuild.Models.Account;
using WarriorsGuild.Providers;

namespace WarriorsGuild.Areas.Account
{
    [Authorize]
    [Route( "api/Profile" )]
    [ApiController]
    public class ProfileController : ControllerBase
    {
        public readonly UserManager<ApplicationUser> UserManager;
        public readonly IUserProvider _userProvider;

        private readonly IAccountRepository _accountRepository;
        private readonly IQueryableExecutor _queries;
        private readonly IUnitOfWork _uow;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly SessionManager sessionManager;
        private readonly IWebHostEnvironment Environment;
        private readonly ILogger<ProfileController> _logger;
        private readonly IEmailSendHelper _emailSendHelper;

        private IMultipartFormReader _multipartFormReader { get; }
        private readonly long _fileSizeLimit;

        public ProfileController( UserManager<ApplicationUser> userManager, IMultipartFormReader multipartReader, IUserProvider userProvider, IAccountRepository accountRepository, IQueryableExecutor queries, IUnitOfWork uow,
                            IHttpContextAccessor httpContextAccessor, SessionManager sessionManager, IWebHostEnvironment environment, IConfiguration config, ILogger<ProfileController> logger, IEmailSendHelper emailSendHelper )
        {
            UserManager = userManager;
            _multipartFormReader = multipartReader;
            _accountRepository = accountRepository;
            _queries = queries;
            _uow = uow;
            this._httpContextAccessor = httpContextAccessor;
            this.sessionManager = sessionManager;
            this.Environment = environment;
            this._logger = logger;
            this._userProvider = userProvider;
            this._emailSendHelper = emailSendHelper;
            _fileSizeLimit = config.GetValue<long>( "FileSizeLimit" );
        }

        // GET api/Profile
        [HttpGet]
        public async Task<MeViewModel> Get( CancellationToken cancellationToken )
        {
            var myUserId = _userProvider.GetMyUserId( User );
            var user = await _userProvider.GetUserProfileAsync( myUserId.ToString(), cancellationToken );
            var viewModel = new MeViewModel();
            viewModel.Me = MapUserToProfile( user );
            viewModel.ChildUsers = user.ChildUsers?.Select( MapUserToProfile ).ToArray() ?? new UserProfile[ 0 ];
            return viewModel;
        }

        private UserProfile MapUserToProfile( ApplicationUser user )
        {
            return new UserProfile()
            {
                FirstName = user.FirstName,
                LastName = user.LastName,
                AddressLine1 = user.AddressLine1,
                AddressLine2 = user.AddressLine2,
                City = user.City,
                Email = user.Email,
                Id = user.Id,
                PhoneNumber = user.PhoneNumber,
                PostalCode = user.PostalCode,
                ShirtSize = user.ShirtSize,
                FavoriteVerse = user.FavoriteMovie,
                Hobbies = user.Hobbies,
                InterestingFact = user.InterestingFact,
                FavoriteMovie = user.FavoriteMovie,
                State = user.State,
                TwoFactorEnabled = user.TwoFactorEnabled,
                UserName = user.UserName,
                Avatar = (user.Avatar != null ? Convert.ToBase64String( user.Avatar.Data ) : null),
                AvatarContentType = user.Avatar?.ContentType,
                BirthDate = user.BirthDate
            };
        }

        [HttpPost]
        public async Task<ActionResult> PostMe( [FromForm] EditProfileViewModel model, CancellationToken cancellationToken )
        {
            var myUserId = _userProvider.GetMyUserId( User );
            if ( model.User.Id != myUserId.ToString() )
            {
                return BadRequest( new ProblemDetails { Detail = "The profile can only be saved for the signed-in user.", Status = StatusCodes.Status400BadRequest, Title = "Bad Request" } );
            }

            if ( !ModelState.IsValid )
            {
                return BadRequest( new ValidationProblemDetails( ModelState ) );
            }

            var user = await UserManager.FindByIdAsync( model.User.Id );
            var currentEmailAddress = user.Email;
            var emailChanged = !EmailsMatch( currentEmailAddress, model.User.Email );
            if ( emailChanged || !string.IsNullOrWhiteSpace( model.User.EmailConfirmed ) )
            {
                if ( !EmailsMatch( model.User.EmailConfirmed, model.User.Email ) )
                {
                    ModelState.AddModelError( "User.EmailConfirmed", "The Email Address and its confirmation must match" );
                    return BadRequest( new ValidationProblemDetails( ModelState ) );
                }
            }

            if ( emailChanged )
            {
                var existingUser = model.User.Email != null ? await UserManager.FindByEmailAsync( model.User.Email ) : null;
                if ( existingUser != null && existingUser.Id != user.Id )
                {
                    ModelState.AddModelError( "User.Email", $"An account already exists with email {model.User.Email}." );
                    return BadRequest( new ValidationProblemDetails( ModelState ) );
                }
            }

            user.FirstName = model.User.FirstName;
            user.LastName = model.User.LastName;
            user.AddressLine1 = model.User.AddressLine1;
            user.AddressLine2 = model.User.AddressLine2;
            user.City = model.User.City;
            user.State = model.User.State;
            user.PostalCode = model.User.PostalCode;
            user.PhoneNumber = model.User.PhoneNumber;
            user.ShirtSize = model.User.ShirtSize;
            user.UserName = model.User.UserName;
            user.FavoriteVerse = model.User.FavoriteVerse;
            user.Hobbies = model.User.Hobbies;
            user.InterestingFact = model.User.InterestingFact;
            user.FavoriteMovie = model.User.FavoriteMovie;
            user.BirthDate = model.User.BirthDate;

            var updateResult = await UserManager.UpdateAsync( user );
            if ( !updateResult.Succeeded )
            {
                AddIdentityErrors( updateResult );
                return BadRequest( new ValidationProblemDetails( ModelState ) );
            }

            var confirmationEmailSent = true;
            if ( emailChanged )
            {
                var setEmailResult = await UserManager.SetEmailAsync( user, model.User.Email );
                if ( !setEmailResult.Succeeded )
                {
                    AddIdentityErrors( setEmailResult );
                    return BadRequest( new ValidationProblemDetails( ModelState ) );
                }

                var code = await UserManager.GenerateEmailConfirmationTokenAsync( user );
                var callbackUrl = Url.Action( "ConfirmEmail", "Account", new { userId = user.Id, code = code }, Request.Scheme );
                confirmationEmailSent = await _emailSendHelper.TrySendAsync( "Confirmation email link", "Please confirm your account by clicking <a href=\"" + callbackUrl + "\">here</a>", user.Email, EmailView.Generic, "Failed to send profile email confirmation", cancellationToken );
            }

            var message = "Your profile has been successfully updated";
            if ( emailChanged )
            {
                message = confirmationEmailSent
                    ? "Your profile has been successfully updated. Check the new email address for a confirmation link before your next sign-in."
                    : "Your profile has been successfully updated, but the confirmation email could not be sent.";
            }
            return Ok( new { message } );
        }

        private bool EmailsMatch( string? left, string? right )
        {
            return string.Equals( left?.Trim(), right?.Trim(), StringComparison.OrdinalIgnoreCase );
        }

        private void AddIdentityErrors( IdentityResult result )
        {
            foreach ( var error in result.Errors )
            {
                ModelState.AddModelError( string.Empty, error.Description );
            }
        }

        // GET api/Profile
        [HttpPost( "SetActiveWarrior" )]
        public async Task<ActionResult> SetActiveWarrior( [FromBody] string id, CancellationToken cancellationToken )
        {
            if ( id != null && id != "undefined" )
            {
                var currentUser = await Get( cancellationToken );
                if ( currentUser.ChildUsers.Any( c => c.Id == id ) )
                {
                    sessionManager.UserIdForStatuses = id;
                    return Ok();
                }
                else
                {
                    return BadRequest( new ProblemDetails { Detail = "User not found", Status = StatusCodes.Status400BadRequest, Title = "Bad Request" } );
                }
            }
            else
            {
                sessionManager.UserIdForStatuses = null;
                return Ok();
            }
        }

        // GET api/Profile
        [HttpPost( "TogglePreviewMode" )]
        public ActionResult TogglePreviewMode()
        {
            sessionManager.PreviewMode = !sessionManager.PreviewMode;
            return Ok();
        }

        [HttpPost( "UploadAvatar" )]
        [Authorize]
        [IgnoreAntiforgeryToken]
        [DisableFormValueModelBinding]
        public async Task<ActionResult<Byte[]>> UploadAvatar( CancellationToken cancellationToken )
        {
            var myUserId = _userProvider.GetMyUserId( User );
            var user = await _userProvider.GetUserWithAvatarAsync( myUserId.ToString(), cancellationToken );
            await _multipartFormReader.Read( Request, ModelState, new[] { ".png", ".jpg", ".gif" }, _fileSizeLimit, async requestData =>
            {
                var contentPath = this.Environment.WebRootPath;

                var updateAvatar = user.Avatar != null;
                var fileData = requestData.FileData.First();
                var ext = Path.GetExtension( fileData.ContentDisposition.FileName.Value ).ToLowerInvariant();
                user.Avatar = user.Avatar ?? new AvatarDetail();
                user.Avatar.UserId = myUserId;
                user.Avatar.Data = fileData.Content;
                user.Avatar.Extension = ext;
                user.Avatar.ContentType = MimeTypeMap.GetMimeType( fileData.Extension );
                if ( updateAvatar )
                {
                    _accountRepository.UpdateAvatar( user.Avatar );
                }
                else
                {
                    _accountRepository.AddAvatar( user.Avatar );
                }
                await _uow.SaveChangesAsync( cancellationToken );

                _logger.LogInformation(
                    "Uploaded file '{TrustedFileNameForDisplay}'", fileData.ContentDisposition.FileName.Value );
            }, cancellationToken );
            if ( !ModelState.IsValid )
            {
                return BadRequest( new ValidationProblemDetails( ModelState ) );
            }
            var fileResult = new UploadResult();
            fileResult.FileData = Convert.ToBase64String( user.Avatar.Data );
            fileResult.ContentType = user.Avatar.ContentType;
            return Ok( fileResult );
        }



        [HttpGet( "{userId}/Avatar" )]
        [Authorize]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> DownloadAvatar( string userId, CancellationToken cancellationToken )
        {
            var user = await _userProvider.GetUserWithAvatarAsync( userId, cancellationToken );
            if ( user?.Avatar?.Data == null || user.Avatar.Data.Length == 0 )
            {
                return NotFound();
            }

            return File( user.Avatar.Data, user.Avatar.ContentType );
        }
    }
}