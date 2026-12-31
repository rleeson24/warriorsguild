using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Data.Models.Ranks;
using WarriorsGuild.DataAccess;
using WarriorsGuild.DataAccess.Models;
using WarriorsGuild.Ranks.Mappers;
using WarriorsGuild.Ranks.ViewModels;

namespace WarriorsGuild.Ranks
{
    public class RankRequirementProvider : IRankRequirementProvider
    {
        private readonly IRankStatusProvider rankStatusProvider;
        private IRankMapper _rankMapper { get; }
        private IUnitOfWork _uow { get; }
        private IRankRepository _repo { get; }
        private IQueryableExecutor _queries { get; }
        private IProofOfCompletionRepository _proofRepo { get; }

        public RankRequirementProvider( IUnitOfWork uow, IRankRepository repo, IProofOfCompletionRepository proofRepo, IQueryableExecutor queries, IRankMapper rankMapper, IRankStatusProvider rankStatusProvider )
        {
            _uow = uow;
            _repo = repo;
            _proofRepo = proofRepo;
            _queries = queries;
            this.rankStatusProvider = rankStatusProvider;
            _rankMapper = rankMapper;
        }

        public async Task<IEnumerable<MinimalCrossDetail>> GetCrossesForRankReq( Guid rankId, Guid requirementId, CancellationToken cancellationToken )
        {
            return await _queries.ToArrayAsync( _repo.RankCrossesWithCross.Where( r => r.RankId == rankId && r.RankRequirementId == requirementId )
                                                .Select( r => new MinimalCrossDetail()
                                                {
                                                    Id = r.CrossId,
                                                    Name = r.Cross.Name,
                                                    ImageUploaded = r.Cross.ImageUploaded,
                                                    ImageExtension = r.Cross.ImageExtension
                                                } ), cancellationToken );
        }

        public async Task<RankRequirement> GetRequirementAsync( Guid rankId, Guid requirementId, CancellationToken cancellationToken )
        {
            return await _queries.SingleOrDefaultAsync( _repo.RankRequirements.Where( rr => rr.RankId == rankId && rr.Id == requirementId ), cancellationToken );
        }

        public async Task<IEnumerable<RankRequirementViewModel>> GetRequirementsWithStatus( Guid rankId, Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            var requirements = await _queries.ToArrayAsync( _repo.RankRequirements.Where( rr => rr.RankId == rankId ).OrderBy( rr => rr.Index ), cancellationToken );
            if ( requirements == null || !requirements.Any() ) return null;

            var statuses = await rankStatusProvider.GetStatusesAsync( rankId, userIdForStatuses, cancellationToken );
            var completedRings = requirements.Any( r => r.RequireRing )
                ? await _queries.ToArrayAsync( _repo.RankStatusRingsWithRing.Where( r => r.RankId == rankId && r.UserId == userIdForStatuses ), cancellationToken )
                : Array.Empty<RankStatusCompletedRing>();
            var rankCrosses = requirements.Any( r => r.RequireCross )
                ? await _queries.ToArrayAsync( _repo.RankCrossesWithCross.Where( r => r.RankId == rankId ), cancellationToken )
                : Array.Empty<RankRequirementCross>();
            var requirementIds = requirements.Where( r => r.RequireAttachment ).Select( r => r.Id ).ToArray();
            var attachments = requirementIds.Length == 0
                ? Array.Empty<ProofOfCompletionAttachment>()
                : await _queries.ToArrayAsync( _proofRepo.Attachments.Where( a => requirementIds.Contains( a.RequirementId ) && a.UserId == userIdForStatuses ), cancellationToken );

            var result = new List<RankRequirementViewModel>();
            foreach ( var requirement in requirements )
            {
                var status = statuses?.FirstOrDefault( s => s.RankRequirementId == requirement.Id );
                IEnumerable<MinimalRingDetail> rings = new MinimalRingDetail[ 0 ];
                IEnumerable<MinimalCrossDetail> crosses = new MinimalCrossDetail[ 0 ];
                IEnumerable<MinimalGoalDetail> requirementAttachments = new MinimalGoalDetail[ 0 ];
                if ( requirement.RequireRing && status != null )
                {
                    rings = completedRings.Where( r => r.RankRequirementId == requirement.Id ).Select( r => new MinimalRingDetail()
                    {
                        Id = r.RingId,
                        Name = r.Ring.Name,
                        ImageUploaded = r.Ring.ImageUploaded,
                        ImageExtension = r.Ring.ImageExtension
                    } ).ToArray();
                }
                if ( requirement.RequireCross )
                {
                    crosses = rankCrosses.Where( r => r.RankRequirementId == requirement.Id ).Select( r => new MinimalCrossDetail()
                    {
                        Id = r.CrossId,
                        Name = r.Cross.Name,
                        ImageUploaded = r.Cross.ImageUploaded,
                        ImageExtension = r.Cross.ImageExtension
                    } ).ToArray();
                }
                if ( requirement.RequireAttachment && status != null )
                {
                    requirementAttachments = attachments.Where( a => a.RequirementId == requirement.Id ).Select( a => new MinimalAttachmentDetail() { Id = a.Id } ).ToArray();
                }
                result.Add( _rankMapper.CreateRequirementViewModel( requirement, status?.WarriorCompleted, status?.GuardianCompleted, rings, crosses, requirementAttachments ) );
            }
            return result;
        }

        public async Task UpdateRequirementsAsync( Guid rankId, IEnumerable<RankRequirementViewModel> requirements, CancellationToken cancellationToken )
        {
            var existingRequirements = await _queries.ToArrayAsync( _repo.RankRequirements.Where( rr => rr.RankId == rankId ), cancellationToken );
            foreach ( var existingChild in existingRequirements )
            {
                if ( !requirements.Any( c => c.Id == existingChild.Id ) )
                {
                    _repo.Remove( existingChild );
                }
            }

            var crossesToRemove = await _queries.ToArrayAsync( _repo.RankCrosses.Where( rc => rc.RankId == rankId ), cancellationToken );
            foreach ( var cross in crossesToRemove )
            {
                _repo.Remove( cross );
            }

            foreach ( var childModel in requirements )
            {
                var existingChild = existingRequirements
                    .Where( c => c.Id == childModel.Id )
                    .SingleOrDefault();
                if ( !childModel.RequireRing ) childModel.RequiredRingCount = null;
                if ( !childModel.RequireCross ) childModel.RequiredCrossCount = null;
                if ( existingChild != null )
                {
                    existingChild.RequireRing = childModel.RequireRing;
                    existingChild.RequireCross = childModel.RequireCross;
                    existingChild.RequireAttachment = childModel.RequireAttachment;
                    existingChild.RequiredRingType = childModel.RequiredRingType;
                    existingChild.RequiredRingCount = childModel.RequiredRingCount;
                    existingChild.RequiredCrossCount = childModel.RequiredCrossCount;
                    existingChild.Weight = childModel.Weight;
                    existingChild.Index = childModel.Index;
                    existingChild.ActionToComplete = childModel.ActionToComplete;
                    existingChild.SeeHowLink = childModel.SeeHowLink;
                    existingChild.Optional = childModel.Optional;
                    existingChild.InitiatedByGuardian = childModel.InitiatedByGuardian;
                    existingChild.ShowAtPercent = childModel.ShowAtPercent;
                    _repo.Update( existingChild );
                }
                else
                {
                    _repo.Add( childModel );
                }

                foreach ( var cross in childModel.CrossesToComplete )
                {
                    _repo.Add( new RankRequirementCross()
                    {
                        RankId = childModel.RankId,
                        RankRequirementId = childModel.Id,
                        CrossId = cross.Id
                    } );
                }
            }

            await _uow.SaveChangesAsync( cancellationToken );
        }
    }
}
