using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Data.Models.Ranks;
using WarriorsGuild.DataAccess;
using WarriorsGuild.Email;
using WarriorsGuild.Helpers.Utilities;
using WarriorsGuild.Providers;
using WarriorsGuild.Ranks.Mappers;
using WarriorsGuild.Ranks.ViewModels;
using WarriorsGuild.Storage;

namespace WarriorsGuild.Ranks
{
    public class RankRequirementProvider : IRankRequirementProvider
    {
        private readonly IRankStatusProvider rankStatusProvider;
        private IRankMapper _rankMapper { get; }
        private IUnitOfWork _uow { get; }
        private IRankRepository _repo { get; }

        public RankRequirementProvider( IUnitOfWork uow, IRankRepository repo, IRankMapper rankMapper, IRankStatusProvider rankStatusProvider )
        {
            _uow = uow;
            _repo = repo;
            this.rankStatusProvider = rankStatusProvider;
            _rankMapper = rankMapper;
        }

        public async Task<IEnumerable<MinimalCrossDetail>> GetCrossesForRankReq( Guid rankId, Guid requirementId, CancellationToken cancellationToken )
        {
            return await _repo.CrossesForRankReq( rankId, requirementId, cancellationToken );
        }

        public async Task<RankRequirement> GetRequirementAsync( Guid rankId, Guid requirementId, CancellationToken cancellationToken )
        {
            return await _repo.GetRequirements( rankId ).AsNoTracking().SingleOrDefaultAsync( rr => rr.RankId == rankId && rr.Id == requirementId, cancellationToken );
        }

        public async Task<IEnumerable<RankRequirementViewModel>> GetRequirementsWithStatus( Guid rankId, Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            var requirements = await _repo.GetRequirements( rankId ).AsNoTracking().ToArrayAsync( cancellationToken );
            if ( requirements == null || !requirements.Any() ) return null;

            var statuses = await rankStatusProvider.GetStatusesAsync( rankId, userIdForStatuses, cancellationToken );

            var result = new List<RankRequirementViewModel>();
            foreach ( var requirement in requirements )
            {
                var status = statuses?.FirstOrDefault( s => s.RankRequirementId == requirement.Id );
                IEnumerable<MinimalRingDetail> rings = new MinimalRingDetail[ 0 ];
                IEnumerable<MinimalCrossDetail> crosses = new MinimalCrossDetail[ 0 ];
                IEnumerable<MinimalGoalDetail> attachments = new MinimalGoalDetail[ 0 ];
                if ( requirement.RequireRing && status != null )
                {
                    rings = await rankStatusProvider.GetRingsForRankStatus( requirement.RankId, requirement.Id, userIdForStatuses, cancellationToken );
                }
                if ( requirement.RequireCross )
                {
                    crosses = await GetCrossesForRankReq( requirement.RankId, requirement.Id, cancellationToken );
                }
                if ( requirement.RequireAttachment && status != null )
                {
                    attachments = await rankStatusProvider.GetAttachmentsForRankStatus( requirement.Id, userIdForStatuses, cancellationToken );
                }
                result.Add( _rankMapper.CreateRequirementViewModel( requirement, status?.WarriorCompleted, status?.GuardianCompleted, rings, crosses, attachments ) );
            }
            return result;
        }

        public async Task UpdateRequirementsAsync( Guid rankId, IEnumerable<RankRequirementViewModel> requirements, CancellationToken cancellationToken )
        {
            var existingRequirements = await _repo.GetRequirements( rankId ).ToArrayAsync( cancellationToken );
            await _repo.UpdateRequirementsAsync( rankId, requirements, existingRequirements, cancellationToken );
            await _uow.SaveChangesAsync( cancellationToken );
        }
    }
}
