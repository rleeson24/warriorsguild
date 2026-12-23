using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Data.Models.Account;
using WarriorsGuild.DataAccess.Models;

namespace WarriorsGuild.DataAccess
{
    public interface IAccountRepository
    {
        IQueryable<ApplicationUser> Users { get; }
        IQueryable<ApplicationUser> UsersWithChildren { get; }
        IQueryable<ApplicationUser> UsersWithAvatar { get; }
        IQueryable<ApplicationUser> UsersWithProfile { get; }
        IQueryable<InvitedEmailAddress> InvitedEmailAddresses { get; }

        Task<string[]> GetGuardianEmailsForWarriorAsync( Guid warriorUserId, CancellationToken cancellationToken );
        Task<ApplicationUser> GetUserByIdAsync( Guid userId, CancellationToken cancellationToken );
        Task<ApplicationUser> FindUserAsync( string userId, CancellationToken cancellationToken );
        void AddInvite( InvitedEmailAddress invite );
        void AddAvatar( AvatarDetail avatar );
        void UpdateAvatar( AvatarDetail avatar );
        void MarkUnchanged( object entity );
    }
}
