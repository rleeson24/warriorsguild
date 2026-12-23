using Microsoft.AspNetCore.Mvc;
using WarriorsGuild.Models;
using WarriorsGuild.Providers;

namespace WarriorsGuild.Areas.Profile.Controllers
{
    [Route( "api/[controller]" )]
    public class ProfileController : ControllerBase
    {
        private readonly IUserProvider _userProvider;

        public ProfileController( IUserProvider userProvider )
        {
            _userProvider = userProvider;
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
