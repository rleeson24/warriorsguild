using System;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Data.Models;

namespace WarriorsGuild.DataAccess
{
    public interface IAccountRepository
    {
        Task<string[]> GetGuardianEmailsForWarriorAsync( Guid warriorUserId, CancellationToken cancellationToken );
        Task<ApplicationUser> GetUserByIdAsync( Guid userId, CancellationToken cancellationToken );
    }
}
