using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WarriorsGuild.Areas.Profile;
using WarriorsGuild.Models;
using WarriorsGuild.Providers;
using static IdentityServer4.IdentityServerConstants;

namespace WarriorsGuild.Areas.Profile.Controllers
{
    [Route( "api/[controller]" )]
    public class ProfileController : ControllerBase
    {
        private readonly IUserProvider _userProvider;
        private readonly IProfileProgress _profileProgress;

        public ProfileController( IUserProvider userProvider, IProfileProgress profileProgress )
        {
            _userProvider = userProvider;
            _profileProgress = profileProgress;
        }

        [HttpGet( "{id}/progress" )]
        [Authorize( LocalApi.PolicyName )]
        [Authorize( Policy = "MustBeSubscriber" )]
        public async Task<ActionResult<ProfileProgressViewModel>> GetProgress( Guid id, CancellationToken cancellationToken )
        {
            var result = await _profileProgress.GetProgressAsync( id, cancellationToken );
            if ( result == null )
            {
                return NotFound();
            }

            return Ok( result );
        }

        [HttpGet( "{id}" )]
        public async Task<ProfileViewModel> Get( string id, CancellationToken cancellationToken )
        {
            var user = await _userProvider.GetUserWithAvatarAsync( id, cancellationToken );
            var model = new ProfileViewModel( true, id.ToString() );
            model.FullName = $"{user.FirstName.Trim()} {user.LastName.Trim()}";
            model.AvatarSrc = user.Avatar != null && user.Avatar.Data.Length > 0 ? $"data:{user.Avatar.ContentType};base64,{Convert.ToBase64String( user.Avatar.Data )}" : String.Empty;
            model.FavoriteVerse = user.FavoriteVerse;
            model.Hobbies = user.Hobbies;
            model.InterestingFact = user.InterestingFact;
            model.FavoriteMovie = user.FavoriteMovie;
            model.PhotoUploaded = (DateTime?)null;
            return model;
        }
    }
}
