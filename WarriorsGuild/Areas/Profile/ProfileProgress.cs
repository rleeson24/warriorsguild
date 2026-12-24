using Microsoft.Extensions.DependencyInjection;
using WarriorsGuild.Crosses;
using WarriorsGuild.Crosses.Mappers;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Data.Models.Crosses;
using WarriorsGuild.Data.Models.Rings;
using WarriorsGuild.Models;
using WarriorsGuild.Providers;
using WarriorsGuild.Ranks;
using WarriorsGuild.Ranks.ViewModels;
using WarriorsGuild.Rings;

namespace WarriorsGuild.Areas.Profile
{
    public interface IProfileProgress
    {
        Task<ProfileProgressViewModel?> GetProgressAsync( Guid viewedUserId, CancellationToken cancellationToken );
    }

    public class ProfileProgress : IProfileProgress
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ICrossMapper _crossMapper;

        public ProfileProgress( IServiceScopeFactory scopeFactory, ICrossMapper crossMapper )
        {
            _scopeFactory = scopeFactory;
            _crossMapper = crossMapper;
        }

        public async Task<ProfileProgressViewModel?> GetProgressAsync( Guid viewedUserId, CancellationToken cancellationToken )
        {
            var viewedUser = await ReadAsync<IUserProvider, ApplicationUser>( p => p.FindUserAsync( viewedUserId.ToString(), cancellationToken ) );
            if ( viewedUser == null )
            {
                return null;
            }

            var rankTask = ReadAsync<IRanksProvider, MyRankViewModel>( p => p.GetCurrentRankAsync( viewedUserId, cancellationToken ) );
            var pinnedRingsTask = ReadAsync<IRingsProvider, IEnumerable<PinnedRing>>( p => p.GetActivePinnedRings( viewedUserId, cancellationToken ) );
            var pinnedCrossesTask = ReadAsync<ICrossProvider, IEnumerable<PinnedCross>>( p => p.GetActivePinnedCrosses( viewedUserId, cancellationToken ) );
            var completedRingsTask = ReadAsync<IRingsProvider, IEnumerable<Ring>>( p => p.GetCompletedAsync( viewedUserId, cancellationToken ) );
            var completedCrossesTask = ReadAsync<ICrossProvider, IEnumerable<Cross>>( p => p.GetCompletedAsync( viewedUserId, cancellationToken ) );

            await Task.WhenAll( rankTask, pinnedRingsTask, pinnedCrossesTask, completedRingsTask, completedCrossesTask );

            var rank = await rankTask;
            var requirements = Array.Empty<RankRequirementViewModel>();
            if ( rank?.WorkingRank != null )
            {
                requirements = (await ReadAsync<IRankRequirementProvider, IEnumerable<RankRequirementViewModel>>( p => p.GetRequirementsWithStatus( rank.WorkingRank.Id, viewedUserId, cancellationToken ) )).ToArray();
            }

            return new ProfileProgressViewModel
            {
                Rank = rank ?? new MyRankViewModel(),
                Requirements = requirements,
                PinnedRings = (await pinnedRingsTask).ToArray(),
                PinnedCrosses = (await pinnedCrossesTask).ToArray(),
                CompletedRings = (await completedRingsTask).ToArray(),
                CompletedCrosses = (await completedCrossesTask).Select( _crossMapper.MapToViewModel ).ToArray()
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
