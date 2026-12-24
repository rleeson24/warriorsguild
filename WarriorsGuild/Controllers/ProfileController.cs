using Microsoft.AspNetCore.Mvc;
using WarriorsGuild.Models;
using WarriorsGuild.Providers;

namespace WarriorsGuild.Controllers
{
    public class ProfileController : Controller
    {
        private IUserProvider _userProvider;

        public ProfileController( IUserProvider userProvider )
        {
            _userProvider = userProvider;
        }

        // GET: Profile
        [HttpGet( "Profile/{id}" )]
        public async Task<IActionResult> Index( Guid id )
        {
            var user = await _userProvider.GetUserWithAvatarAsync( id.ToString(), HttpContext.RequestAborted );
            var model = new ProfileViewModel( true, id.ToString() );
            model.FullName = $"{user.FirstName.Trim()} {user.LastName.Trim()}";
            model.AvatarSrc = user.Avatar != null && user.Avatar.Data.Length > 0 ? $"data:{user.Avatar.ContentType};base64,{Convert.ToBase64String( user.Avatar.Data )}" : string.Empty;
            model.FavoriteVerse = user.FavoriteVerse;
            model.Hobbies = user.Hobbies;
            model.InterestingFact = user.InterestingFact;
            model.FavoriteMovie = user.FavoriteMovie;
            model.PhotoUploaded = null;

            return View( model );
        }

        //[Route( "Avatar" )]
        //public async Task<ActionResult<Product>> GetAvatar()
        //{
        //    if ( !this.Request.Content.IsMimeMultipartContent() )
        //    {
        //        throw new HttpResponseException( HttpStatusCode.UnsupportedMediaType );
        //    }
        //    var userId = User.FindFirstValue( claimType: "sub" );
        //    var user = UserManager.Users.Include( u => u.Avatar ).Single( u => u.Id == userId );
        //    var tmpPath = Path.GetTempFileName();
        //    File.WriteAllBytes( tmpPath, user.Avatar.Data );

        //    return new WarriorsGuild.Models.FileResult( tmpPath, null, user.Avatar.ContentType );
        //}
    }
}