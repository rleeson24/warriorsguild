using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Data.Models.Ranks;
using WarriorsGuild.DataAccess;
using WarriorsGuild.Ranks.Mappers;
using WarriorsGuild.Ranks.Models;
using WarriorsGuild.Ranks.ViewModels;
using WarriorsGuild.Helpers.Utilities;
using WarriorsGuild.Models;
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
        private IQueryableExecutor _queries { get; }
        private IRankMapper _rankMapper { get; }
        private IBlobProvider FileProvider { get; }
        private IDateTimeProvider _dateTimeProvider { get; }

        public RanksProvider( IUnitOfWork uow, IRankRepository repo, IQueryableExecutor queries, IRankMapper rankMapper, IBlobProvider fileProvider, IDateTimeProvider dateTimeProvider )
        {
            _uow = uow;
            _repo = repo;
            _queries = queries;
            _rankMapper = rankMapper;
            FileProvider = fileProvider;
            _dateTimeProvider = dateTimeProvider;
        }

        public async Task<IEnumerable<Rank>> GetListAsync( Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            return await _queries.ToArrayAsync( _repo.Ranks.OrderBy( r => r.Index ), cancellationToken );
        }

        public async Task<Rank> GetPublicAsync( CancellationToken cancellationToken )
        {
            return await _queries.FirstOrDefaultAsync( _repo.Ranks.OrderBy( r => r.Index ), cancellationToken );
        }

        public async Task<Rank> GetAsync( Guid id, CancellationToken cancellationToken )
        {
            return await _queries.SingleOrDefaultAsync( _repo.Ranks.Where( r => r.Id == id ), cancellationToken );
        }

        public async Task<MyRankViewModel> GetCurrentRankAsync( Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            var result = new MyRankViewModel();

            var highestRankWithCompletions = await GetHighestRankWithCompletionsAsync( userIdForStatuses, cancellationToken );
            if ( highestRankWithCompletions != null )
            {
                var completedRequirements = highestRankWithCompletions.Requirements.Where( r => highestRankWithCompletions.Statuses.Where( s => s.GuardianCompleted.HasValue ).Any( s => s.RankRequirementId == r.Id ) );
                var percentageCompleted = completedRequirements.Sum( r => r.Weight );
                highestRankWithCompletions.Requirements = new RankRequirement[ 0 ];

                result.CompletedRank = _rankMapper.MapToRankViewModel( highestRankWithCompletions, percentageCompleted );
                result.CompletedCompletionPercentage = percentageCompleted;
            }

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
                result.WorkingRank = _rankMapper.MapToRankViewModel( await GetRankByIndexAsync( workingRankIndex, cancellationToken ), 0 );
            }
            else if ( result.CompletedCompletionPercentage < 100 )
            {
                result.WorkingCompletionPercentage = result.CompletedCompletionPercentage;
                result.WorkingRank = result.CompletedRank;
            }
            else if ( result.CompletedRank.Index > 0 )
            {
                result.WorkingRank = _rankMapper.MapToRankViewModel( await GetRankByIndexAsync( result.CompletedRank.Index + 1, cancellationToken ), 0 );
            }

            return result;
        }

        public async Task UpdateAsync( Guid id, Rank rank, CancellationToken cancellationToken )
        {
            var existingParent = await _queries.SingleOrDefaultAsync( _repo.RanksWithRequirements.Where( r => r.Id == id ), cancellationToken );
            if ( existingParent != null )
            {
                var tracked = await _repo.FindRankAsync( id, cancellationToken );
                tracked.Name = rank.Name;
                tracked.Description = rank.Description;
                _repo.Update( tracked );
                await _uow.SaveChangesAsync( cancellationToken );
            }
        }

        public async Task<Rank> AddAsync( CreateRankModel input, CancellationToken cancellationToken )
        {
            var maxIndexInDb = await GetMaxRankIndexAsync( cancellationToken );
            var rank = _rankMapper.CreateRank( input.Description, input.Name, maxIndexInDb + 1 );
            _repo.Add( rank );
            await _uow.SaveChangesAsync( cancellationToken );
            return rank;
        }

        public async Task DeleteRankAsync( Guid rankId, CancellationToken cancellationToken )
        {
            var rank = await _repo.FindRankAsync( rankId, cancellationToken );
            if ( rank == null )
            {
                return;
            }

            _repo.Remove( rank );
            await _uow.SaveChangesAsync( cancellationToken );
        }

        public async Task<IEnumerable<Rank>> UpdateOrderAsync( IEnumerable<GoalIndexEntry> request, CancellationToken cancellationToken )
        {
            var allRanks = await _queries.ToArrayAsync( _repo.Ranks, cancellationToken );
            foreach ( var rank in request )
            {
                var rankToShift = await _repo.FindRankAsync( rank.Id, cancellationToken );
                rankToShift.Index = rank.Index;
                _repo.Update( rankToShift );
            }
            await _uow.SaveChangesAsync( cancellationToken );
            return await _queries.ToArrayAsync( _repo.Ranks.OrderBy( r => r.Index ), cancellationToken );
        }

        public async Task<FileDetail> GetImage( Guid rankId, CancellationToken cancellationToken )
        {
            var fileResult = await FileProvider.DownloadFile( WarriorsGuildFileType.RankImage, rankId.ToString(), cancellationToken );
            return new FileDetail( fileResult.FilePathToServe, null, fileResult.ContentType );
        }

        public async Task UploadImageAsync( Guid rankId, string fileExtension, string localFileName, string mediaType, CancellationToken cancellationToken )
        {
            var rank = await _repo.FindRankAsync( rankId, cancellationToken );
            if ( rank != null )
            {
                rank.ImageUploaded = _dateTimeProvider.GetCurrentDateTime();
                rank.ImageExtension = fileExtension;
                _repo.Update( rank );
                await _uow.SaveChangesAsync( cancellationToken );
            }
        }

        public async Task UploadGuideAsync( Guid rankId, string fileExtension, byte[] file, string mediaType, CancellationToken cancellationToken )
        {
            await FileProvider.UploadFileAsync( WarriorsGuildFileType.Guide, file, rankId.ToString(), mediaType, cancellationToken );

            var rank = await _repo.FindRankAsync( rankId, cancellationToken );
            if ( rank != null )
            {
                rank.GuideUploaded = _dateTimeProvider.GetCurrentDateTime();
                rank.GuideFileExtension = fileExtension;
                _repo.Update( rank );
                await _uow.SaveChangesAsync( cancellationToken );
            }
        }

        public async Task<FileDetail> GetGuideAsync( Guid rankId, CancellationToken cancellationToken )
        {
            var fileResult = await FileProvider.DownloadFile( WarriorsGuildFileType.Guide, rankId.ToString(), cancellationToken );
            var rank = await _queries.SingleOrDefaultAsync( _repo.Ranks.Where( r => r.Id == rankId && r.GuideUploaded.HasValue ), cancellationToken );
            return new FileDetail( fileResult.FilePathToServe, rank?.Name + rank?.GuideFileExtension, fileResult.ContentType );
        }

        private async Task<int> GetMaxRankIndexAsync( CancellationToken cancellationToken )
        {
            var rankIndexes = _repo.Ranks.Select( r => r.Index );
            if ( await _queries.AnyAsync( rankIndexes, cancellationToken ) )
            {
                return await _queries.MaxAsync( rankIndexes, cancellationToken );
            }

            return 0;
        }

        private async Task<Rank> GetRankByIndexAsync( int index, CancellationToken cancellationToken )
        {
            return await _queries.FirstOrDefaultAsync( _repo.Ranks.Where( r => r.Index == index ), cancellationToken );
        }

        private async Task<Rank> GetHighestRankWithCompletionsAsync( Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            var query =
                from p in _repo.RanksWithRequirements
                where _repo.RankStatuses.Any( s => s.RankId == p.Id && s.UserId == userIdForStatuses && !s.RecalledByWarriorTs.HasValue && !s.ReturnedTs.HasValue )
                select p;
            var rank = await _queries.FirstOrDefaultAsync( query, cancellationToken );
            if ( rank == null )
            {
                return null;
            }

            rank.Statuses = await _queries.ToArrayAsync( _repo.RankStatuses.Where( s => s.RankId == rank.Id && s.UserId == userIdForStatuses && !s.RecalledByWarriorTs.HasValue && !s.ReturnedTs.HasValue ), cancellationToken );
            return rank;
        }
    }
}
