using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using WarriorsGuild.Data.Models;
using System.Threading;

namespace WarriorsGuild.Providers
{
    public interface IUserProvider
    {
        Task<bool> UserIsRelatedToWarrior( Guid guardianUserId, Guid warriorUserId, CancellationToken cancellationToken );
        Task<String> ValidateUserId( String userId, CancellationToken cancellationToken );
        Task<IEnumerable<ApplicationUser>> GetChildUsers( String guardianUserId, CancellationToken cancellationToken );
        Task<ApplicationUser> GetUserWithAvatarAsync( string userId, CancellationToken cancellationToken );
        Task<ApplicationUser> GetUserWithChildrenAsync( string userId, CancellationToken cancellationToken );
        Task<ApplicationUser> GetUserProfileAsync( string userId, CancellationToken cancellationToken );
        Task<ApplicationUser> FindUserAsync( string userId, CancellationToken cancellationToken );
        Guid GetUserIdForStatuses( ClaimsPrincipal user );
        Guid GetMyUserId( ClaimsPrincipal user );
    }
}