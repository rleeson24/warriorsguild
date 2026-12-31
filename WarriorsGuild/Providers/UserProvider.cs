using System.Security.Claims;
using WarriorsGuild.Data.Models;
using WarriorsGuild.DataAccess;
using WarriorsGuild.Helpers.Utilities;

namespace WarriorsGuild.Providers
{

    public class UserProvider : IUserProvider
    {
        private ISessionManager _sessionManager;
        private IAccountRepository _accountRepository { get; }
        private IQueryableExecutor _queries { get; }

        public UserProvider( IAccountRepository accountRepository, IQueryableExecutor queries, ISessionManager sessionManager )
        {
            _accountRepository = accountRepository;
            _queries = queries;
            this._sessionManager = sessionManager;
        }

        public async Task<bool> UserIsRelatedToWarrior( Guid guardianUserId, Guid warriorUserId, CancellationToken cancellationToken )
        {
            return await _queries.AnyAsync( _accountRepository.UsersWithChildren.Where( u => u.Id == guardianUserId.ToString() && u.ChildUsers.Any( c => c.Id == warriorUserId.ToString() ) ), cancellationToken );
        }

        public async Task<IEnumerable<ApplicationUser>> GetChildUsers( string guardianUserId, CancellationToken cancellationToken )
        {
            return (await _queries.SingleAsync( _accountRepository.UsersWithChildren.Where( u => u.Id == guardianUserId ), cancellationToken )).ChildUsers;
        }

        public async Task<String> ValidateUserId( string userId, CancellationToken cancellationToken )
        {
            if ( String.IsNullOrEmpty( userId ) )
            {
                return "No user was supplied for status update.";
            }
            else if ( await _accountRepository.FindUserAsync( userId, cancellationToken ) == null )
            {
                return "Invalid user was supplied for status update.";
            }
            return null;
        }

        public Task<ApplicationUser> GetUserWithAvatarAsync( string userId, CancellationToken cancellationToken )
        {
            return _queries.SingleAsync( _accountRepository.UsersWithAvatar.Where( u => u.Id == userId ), cancellationToken );
        }

        public Task<ApplicationUser> GetUserWithChildrenAsync( string userId, CancellationToken cancellationToken )
        {
            return _queries.FirstAsync( _accountRepository.UsersWithChildren.Where( u => u.Id == userId ), cancellationToken );
        }

        public Task<ApplicationUser> GetUserProfileAsync( string userId, CancellationToken cancellationToken )
        {
            return _queries.FirstAsync( _accountRepository.UsersWithProfile.Where( u => u.Id == userId ), cancellationToken );
        }

        public Task<ApplicationUser> FindUserAsync( string userId, CancellationToken cancellationToken )
        {
            return _accountRepository.FindUserAsync( userId, cancellationToken );
        }

        public Guid GetUserIdForStatuses( ClaimsPrincipal user )
        {
            if ( user != null && user.IsInRole( "Warrior" ) )
            {
                return GetMyUserId( user );
            }

            var userIdForStatuses = _sessionManager.UserIdForStatuses;
            userIdForStatuses = userIdForStatuses ?? user?.FindFirstValue( claimType: "sub" );
            return userIdForStatuses != null ? Guid.Parse( userIdForStatuses ) : Guid.Empty;
        }

        public Guid GetMyUserId( ClaimsPrincipal user )
        {
            var userId = user.FindFirstValue( claimType: "sub" );
            return userId != null ? Guid.Parse( userId ) : Guid.Empty;
        }
    }
}
