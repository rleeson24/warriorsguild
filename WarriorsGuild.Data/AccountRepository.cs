using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using WarriorsGuild.Data.Models;

namespace WarriorsGuild.DataAccess
{
    public class AccountRepository : IAccountRepository
    {
        private readonly IGuildDbContext _context;

        public AccountRepository( IGuildDbContext context )
        {
            _context = context;
        }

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
    }
}
