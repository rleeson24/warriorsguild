using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Data.Models.Account;
using WarriorsGuild.DataAccess.Models;

namespace WarriorsGuild.DataAccess
{
    public class AccountRepository : IAccountRepository
    {
        private readonly IGuildDbContext _context;

        public AccountRepository( IGuildDbContext context )
        {
            _context = context;
        }

        public IQueryable<ApplicationUser> Users { get { return _context.Users; } }
        public IQueryable<ApplicationUser> UsersWithChildren { get { return _context.Users.Include( u => u.ChildUsers ); } }
        public IQueryable<ApplicationUser> UsersWithAvatar { get { return _context.Users.Include( u => u.Avatar ); } }
        public IQueryable<ApplicationUser> UsersWithProfile { get { return _context.Users.Include( u => u.Avatar ).Include( u => u.ChildUsers ); } }
        public IQueryable<InvitedEmailAddress> InvitedEmailAddresses { get { return _context.InvitedEmailAddresses; } }

        public async Task<string[]> GetGuardianEmailsForWarriorAsync( Guid warriorUserId, CancellationToken cancellationToken )
        {
            return await _context.Users.AsNoTracking()
                .Where( u => u.ChildUsers.Any( cu => cu.Id == warriorUserId.ToString() ) )
                .Select( g => g.Email )
                .ToArrayAsync( cancellationToken );
        }

        public async Task<ApplicationUser> GetUserByIdAsync( Guid userId, CancellationToken cancellationToken )
        {
            return await _context.Users.FindAsync( new object[] { userId.ToString() }, cancellationToken );
        }

        public Task<ApplicationUser> FindUserAsync( string userId, CancellationToken cancellationToken )
        {
            return _context.Users.FindAsync( new object[] { userId }, cancellationToken ).AsTask();
        }

        public void AddInvite( InvitedEmailAddress invite )
        {
            _context.InvitedEmailAddresses.Add( invite );
        }

        public void AddAvatar( AvatarDetail avatar )
        {
            _context.Set<AvatarDetail>().Add( avatar );
        }

        public void UpdateAvatar( AvatarDetail avatar )
        {
            _context.Entry( avatar ).State = EntityState.Modified;
        }

        public void MarkUnchanged( object entity )
        {
            _context.Entry( entity ).State = EntityState.Unchanged;
        }
    }
}
