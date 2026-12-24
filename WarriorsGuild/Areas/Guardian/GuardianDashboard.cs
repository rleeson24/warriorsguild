using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using WarriorsGuild.Areas.Payments;
using WarriorsGuild.Crosses;
using WarriorsGuild.Crosses.Mappers;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Data.Models.Rings;
using WarriorsGuild.Helpers.Utilities;
using WarriorsGuild.Models;
using WarriorsGuild.Models.Guardian;
using WarriorsGuild.Models.Payments;
using WarriorsGuild.Providers;
using WarriorsGuild.Ranks;
using WarriorsGuild.Ranks.ViewModels;
using WarriorsGuild.Rings;

namespace WarriorsGuild.Areas.Guardian
{
    public interface IGuardianDashboard
    {
        Task<GuardianDashboardViewModel> GetDashboardAsync( Guid guardianUserId, CancellationToken cancellationToken );
    }

    public class GuardianDashboard : IGuardianDashboard
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ICrossMapper _crossMapper;
        private readonly IDateTimeProvider _dateTimeProvider;

        public GuardianDashboard( IServiceScopeFactory scopeFactory, ICrossMapper crossMapper, IDateTimeProvider dateTimeProvider )
        {
            _scopeFactory = scopeFactory;
            _crossMapper = crossMapper;
            _dateTimeProvider = dateTimeProvider;
        }

        public async Task<GuardianDashboardViewModel> GetDashboardAsync( Guid guardianUserId, CancellationToken cancellationToken )
        {
            var guardianIdText = guardianUserId.ToString();
            var guardianTask = ReadAsync<IUserProvider, ApplicationUser>( p => p.GetUserWithAvatarAsync( guardianIdText, cancellationToken ) );
            var subscriptionTask = ReadAsync<ISubscriptionManager, MySubscription?>( p => p.GetMySubscriptionAsync( guardianIdText, cancellationToken ) );
            var completedRingsTask = ReadAsync<IRingsProvider, IEnumerable<Ring>>( p => p.GetCompletedAsync( guardianUserId, cancellationToken ) );
            var pinnedRingsTask = ReadAsync<IRingsProvider, IEnumerable<PinnedRing>>( p => p.GetActivePinnedRings( guardianUserId, cancellationToken ) );
            var childUsersTask = ReadAsync<IUserProvider, IEnumerable<ApplicationUser>>( p => p.GetChildUsers( guardianIdText, cancellationToken ) );

            await Task.WhenAll( guardianTask, subscriptionTask, completedRingsTask, pinnedRingsTask, childUsersTask );

            var guardian = await guardianTask;
            var subscription = await subscriptionTask;
            var completedRings = await completedRingsTask;
            var pinnedRings = await pinnedRingsTask;
            var childUsers = (await childUsersTask).ToArray();
            var roleTasks = childUsers.Select( child => ReadAsync<UserManager<ApplicationUser>, bool>( m => m.IsInRoleAsync( child, "Warrior" ) ) ).ToArray();
            var warriorRoles = await Task.WhenAll( roleTasks );
            var warriorTasks = new List<Task<GuardianDashboardWarriorViewModel>>();
            for ( var i = 0; i < childUsers.Length; i++ )
            {
                if ( warriorRoles[ i ] )
                {
                    warriorTasks.Add( LoadWarriorAsync( childUsers[ i ], cancellationToken ) );
                }
            }

            return new GuardianDashboardViewModel
            {
                Guardian = new GuardianSummaryViewModel
                {
                    Id = guardian.Id,
                    Name = $"{guardian.FirstName} {guardian.LastName}",
                    Username = guardian.UserName,
                    HasAvatar = guardian.Avatar != null,
                    SubscriptionDescription = subscription?.BillingAgreement?.PriceOption?.Description,
                    SubscriptionExpires = subscription?.BillingAgreement?.NextPaymentDue ?? _dateTimeProvider.GetCurrentDateTime()
                },
                CompletedPlatinumRings = completedRings.Where( r => r.Type == RingType.Platinum ).ToArray(),
                PinnedRings = pinnedRings.ToArray(),
                Warriors = await Task.WhenAll( warriorTasks )
            };
        }

        private async Task<GuardianDashboardWarriorViewModel> LoadWarriorAsync( ApplicationUser child, CancellationToken cancellationToken )
        {
            var warriorId = Guid.Parse( child.Id );
            var warriorTask = ReadAsync<IUserProvider, ApplicationUser>( p => p.GetUserWithAvatarAsync( child.Id, cancellationToken ) );
            var rankTask = ReadAsync<IRanksProvider, MyRankViewModel>( p => p.GetCurrentRankAsync( warriorId, cancellationToken ) );
            var pinnedRingsTask = ReadAsync<IRingsProvider, IEnumerable<PinnedRing>>( p => p.GetActivePinnedRings( warriorId, cancellationToken ) );
            var pinnedCrossesTask = ReadAsync<ICrossProvider, IEnumerable<WarriorsGuild.Data.Models.Crosses.PinnedCross>>( p => p.GetActivePinnedCrosses( warriorId, cancellationToken ) );
            var completedRingsTask = ReadAsync<IRingsProvider, IEnumerable<Ring>>( p => p.GetCompletedAsync( warriorId, cancellationToken ) );
            var completedCrossesTask = ReadAsync<ICrossProvider, IEnumerable<WarriorsGuild.Data.Models.Crosses.Cross>>( p => p.GetCompletedAsync( warriorId, cancellationToken ) );
            var pendingRankTask = ReadAsync<IRankApprovalsProvider, IEnumerable<WarriorsGuild.Ranks.ViewModels.PendingApprovalDetail>>( p => p.GetPendingApprovalsAsync( warriorId, cancellationToken ) );
            var pendingRingsTask = ReadAsync<IRingsProvider, IEnumerable<WarriorsGuild.Rings.Models.Status.PendingApprovalDetail>>( p => p.GetPendingApprovalsAsync( warriorId, cancellationToken ) );
            var pendingCrossesTask = ReadAsync<ICrossProvider, IEnumerable<WarriorsGuild.Crosses.Crosses.Status.PendingApprovalDetail>>( p => p.GetPendingApprovalsAsync( warriorId, cancellationToken ) );

            await Task.WhenAll( warriorTask, rankTask, pinnedRingsTask, pinnedCrossesTask, completedRingsTask, completedCrossesTask, pendingRankTask, pendingRingsTask, pendingCrossesTask );

            var warriorWithAvatar = await warriorTask;
            var avatar = warriorWithAvatar.Avatar;
            var pendingRankApprovals = await pendingRankTask;

            return new GuardianDashboardWarriorViewModel
            {
                Id = child.Id,
                Name = $"{child.FirstName} {child.LastName}",
                Username = child.UserName,
                AvatarSrc = avatar != null && avatar.Data.Length > 0 ? $"data:{avatar.ContentType};base64,{Convert.ToBase64String( avatar.Data )}" : string.Empty,
                Rank = await rankTask,
                PinnedRings = (await pinnedRingsTask).ToArray(),
                PinnedCrosses = (await pinnedCrossesTask).ToArray(),
                CompletedRings = (await completedRingsTask).ToArray(),
                CompletedCrosses = (await completedCrossesTask).Select( _crossMapper.MapToViewModel ).ToArray(),
                PendingRankApproval = pendingRankApprovals.FirstOrDefault(),
                PendingRingApprovals = (await pendingRingsTask).ToArray(),
                PendingCrossApprovals = (await pendingCrossesTask).ToArray()
            };
        }

        private async Task<TResult> ReadAsync<TService, TResult>( Func<TService, Task<TResult>> read ) where TService : notnull
        {
            using ( var scope = _scopeFactory.CreateScope() )
            {
                var service = scope.ServiceProvider.GetRequiredService<TService>();
                return await read( service );
            }
        }
    }
}
