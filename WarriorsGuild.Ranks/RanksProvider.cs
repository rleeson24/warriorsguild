using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Data.Models.Ranks;
using WarriorsGuild.DataAccess;
using WarriorsGuild.Models;
using WarriorsGuild.Ranks.Mappers;
using WarriorsGuild.Ranks.Models;
using WarriorsGuild.Ranks.ViewModels;
using WarriorsGuild.Storage;
using WarriorsGuild.Storage.Models;

namespace WarriorsGuild.Ranks
{
    public interface IRanksProvider
    {
        Task DeleteRankAsync( Guid id, CancellationToken cancellationToken );
        Task<Rank> GetAsync( Guid id, CancellationToken cancellationToken );
        Task<MyRankViewModel> GetCurrentRankAsync( Guid userIdForStatuses, CancellationToken cancellationToken );
        Task<FileDetail> GetImage( Guid id, CancellationToken cancellationToken );
        Task<IEnumerable<Rank>> GetListAsync( Guid userIdForStatuses, CancellationToken cancellationToken );
        Task<Rank> GetPublicAsync( CancellationToken cancellationToken );
        Task<Rank> AddAsync( CreateRankModel input, CancellationToken cancellationToken );
        Task UpdateAsync( Guid id, Rank rank, CancellationToken cancellationToken );

        Task<IEnumerable<Rank>> UpdateOrderAsync( IEnumerable<GoalIndexEntry> request, CancellationToken cancellationToken );
        Task UploadImageAsync( Guid rankId, string fileExtension, string localFileName, string mediaType, CancellationToken cancellationToken );

        Task<FileDetail> GetGuideAsync( Guid rankId, CancellationToken cancellationToken );
        Task UploadGuideAsync( Guid crossId, string fileExtension, byte[] file, string mediaType, CancellationToken cancellationToken );
    }

    public class RanksProvider : IRanksProvider
    {
        private IUnitOfWork _uow { get; }
        private IRankRepository _repo { get; }
        private IRankMapper _rankMapper { get; }
        private IBlobProvider FileProvider { get; }

        public RanksProvider( IUnitOfWork uow, IRankRepository repo, IRankMapper rankMapper, IBlobProvider fileProvider )
        {
            _uow = uow;
            _repo = repo;
            _rankMapper = rankMapper;
            FileProvider = fileProvider;
        }

        #region Ranks
        public async Task<IEnumerable<Rank>> GetListAsync( Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            return await _repo.List().AsNoTracking().ToArrayAsync( cancellationToken );
        }

        public async Task<Rank> GetPublicAsync( CancellationToken cancellationToken )
        {
            return await _repo.List().AsNoTracking().OrderBy( r => r.Index ).FirstOrDefaultAsync( cancellationToken );
        }

        public async Task<Rank> GetAsync( Guid id, CancellationToken cancellationToken )
        {
            return await _repo.List().AsNoTracking().SingleOrDefaultAsync( r => r.Id == id, cancellationToken );
        }

        public async Task<MyRankViewModel> GetCurrentRankAsync( Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            var result = new MyRankViewModel();

            var highestRankWithCompletions = await _repo.GetHighestRankWithCompletionsAsync( userIdForStatuses, cancellationToken );
            if ( highestRankWithCompletions != null )
            {
                var completedRequirements = highestRankWithCompletions.Requirements.Where( r => highestRankWithCompletions.Statuses.Where( s => s.GuardianCompleted.HasValue ).Any( s => s.RankRequirementId == r.Id ) );
                var percentageCompleted = completedRequirements.Sum( r => r.Weight );
                highestRankWithCompletions.Requirements = new RankRequirement[ 0 ];

                result.CompletedRank = _rankMapper.MapToRankViewModel( highestRankWithCompletions, percentageCompleted );
                result.CompletedCompletionPercentage = percentageCompleted;

            }

            //rank less than 100% - Completed Rank = Working Rank = highest rank
            //rank 100% - Completed Rank = rank, Working Rank = next rank with 0 completion
            if ( result.CompletedCompletionPercentage == 0 )
            {
                var workingRankIndex = 1;
                if ( result.CompletedRank == null )
                {
                }
                else if ( result.CompletedCompletionPercentage < 100 )
                {
                    workingRankIndex = result.CompletedRank.Index;
                }
                else
                {
                    workingRankIndex = result.CompletedRank.Index + 1;
                }
                result.WorkingRank = _rankMapper.MapToRankViewModel( await _repo.GetRankByIndexAsync( workingRankIndex, userIdForStatuses, cancellationToken ), 0 );
            }
            else if ( result.CompletedCompletionPercentage < 100 )
            {
                result.WorkingCompletionPercentage = result.CompletedCompletionPercentage;
                result.WorkingRank = result.CompletedRank;
            }
            else if ( result.CompletedRank.Index > 0 )
            {
                result.WorkingRank = _rankMapper.MapToRankViewModel( await _repo.GetRankByIndexAsync( result.CompletedRank.Index + 1, userIdForStatuses, cancellationToken ), 0 );
            }

            return result;
        }

        public async Task UpdateAsync( Guid id, Rank rank, CancellationToken cancellationToken )
        {
            var existingParent = _repo.Get( id, true );
            if ( existingParent != null )
            {
                existingParent.Name = rank.Name;
                existingParent.Description = rank.Description;

                _repo.Update( id, existingParent );
                await _uow.SaveChangesAsync( cancellationToken );
            }
        }

        public async Task<Rank> AddAsync( CreateRankModel input, CancellationToken cancellationToken )
        {
            var maxIndexInDb = await _repo.GetMaxRankIndexAsync( cancellationToken );
            var rank = _rankMapper.CreateRank( input.Description, input.Name, maxIndexInDb + 1 );
            _repo.Add( rank );
            await _uow.SaveChangesAsync( cancellationToken );
            return rank;
        }

        public async Task DeleteRankAsync( Guid rankId, CancellationToken cancellationToken )
        {
            await _repo.DeleteRankAsync( rankId, cancellationToken );
        }


        public async Task<IEnumerable<Rank>> UpdateOrderAsync( IEnumerable<GoalIndexEntry> request, CancellationToken cancellationToken )
        {
            _repo.UpdateOrder( request );
            await _uow.SaveChangesAsync( cancellationToken );
            return await _repo.List().AsNoTracking().ToArrayAsync( cancellationToken );
        }


        public async Task<FileDetail> GetImage( Guid rankId, CancellationToken cancellationToken )
        {
            var fileResult = await FileProvider.DownloadFile( WarriorsGuildFileType.RankImage, rankId.ToString(), cancellationToken );
            return new FileDetail( fileResult.FilePathToServe, null, fileResult.ContentType );
        }

        public async Task UploadImageAsync( Guid rankId, string fileExtension, string localFileName, string mediaType, CancellationToken cancellationToken )
        {
            //var uploadedFileResult = await FileProvider.UploadFileAsync( WarriorsGuildFileType.RankImage, localFileName, rankId.ToString(), mediaType, cancellationToken );

            var rank = _repo.Get( rankId );
            if ( rank != null )
            {
                _repo.SetHasImage( rank, fileExtension );
                await _uow.SaveChangesAsync( cancellationToken );
            }
        }

        public async Task UploadGuideAsync( Guid rankId, string fileExtension, byte[] file, string mediaType, CancellationToken cancellationToken )
        {
            var uploadedFileResult = await FileProvider.UploadFileAsync( WarriorsGuildFileType.Guide, file, rankId.ToString(), mediaType, cancellationToken );

            var rank = _repo.Get( rankId );
            if ( rank != null )
            {
                _repo.SetHasGuide( rank, fileExtension );
                await _uow.SaveChangesAsync( cancellationToken );
            }
        }

        public async Task<FileDetail> GetGuideAsync( Guid rankId, CancellationToken cancellationToken )
        {
            var fileResult = await FileProvider.DownloadFile( WarriorsGuildFileType.Guide, rankId.ToString(), cancellationToken );
            var rank = await _repo.GetRankWithGuideAsync( rankId, cancellationToken );
            return new FileDetail( fileResult.FilePathToServe, rank?.Name + rank?.GuideFileExtension, fileResult.ContentType );
        }
        #endregion
    }
}
