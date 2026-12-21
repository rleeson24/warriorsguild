using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Helpers.Utilities.Files;
using WarriorsGuild.Ranks.Models.Status;

namespace WarriorsGuild.Ranks
{
    public interface IRecordCompletion
    {
        Task<RecordCompletionResponse> RecordCompletionAsync( RankStatusUpdateModel rankToUpdate, Guid userIdForStatus, CancellationToken cancellationToken );
        Task<List<Guid>> UploadAttachmentsForRankReq( Guid rankId, Guid reqId, IEnumerable<MultipartFileData> fileData, Guid userIdForStatuses, CancellationToken cancellationToken );
    }
    public class RecordCompletion : IRecordCompletion
    {
        private IRanksProvider _ranksProvider { get; }
        private IRankStatusProvider _rankStatusProvider { get; }
        private IRankRequirementProvider _rankRequirementProvider { get; }
        private IRanksProviderHelpers RanksProviderHelpers { get; }

        public RecordCompletion( IRankStatusProvider rankStatusProvider, IRanksProviderHelpers ranksProviderHelpers, IRankRequirementProvider rankRequirementProvider, IRanksProvider ranksProvider )
        {
            _rankStatusProvider = rankStatusProvider;
            RanksProviderHelpers = ranksProviderHelpers;
            _rankRequirementProvider = rankRequirementProvider;
            _ranksProvider = ranksProvider;
        }

        public async Task<RecordCompletionResponse> RecordCompletionAsync( RankStatusUpdateModel rankToUpdate, Guid userIdForStatus, CancellationToken cancellationToken )
        {
            var response = new RecordCompletionResponse();
            var requirement = await _rankRequirementProvider.GetRequirementAsync( rankToUpdate.RankId, rankToUpdate.RankRequirementId, cancellationToken );
            //if ( requirement.RequireCross )
            //{
            //    if ( !rankToUpdate.Crosses.Any() )
            //    {
            //        response.Error = "This Rank requirement requires Crosses";
            //        return response;
            //    }
            //    var approvedOrPendingCrosses = await CrossProvider.GetUnassignedPendingOrApproved( userIdForStatus, cancellationToken );
            //    if ( approvedOrPendingCrosses.Count( c => rankToUpdate.Crosses.Contains( c.CrossId ) ) != rankToUpdate.Crosses.Count() )
            //    {
            //        response.Error = "One or more of the selected crosses have already been used or are no longer available for assignement. Refresh the page to get fresh lists.";
            //        return response;
            //    }
            //}
            //if ( requirement.RequireRing )
            //{
            //    if ( !rankToUpdate.Rings.Any() )
            //    {
            //        response.Error = "This Rank requirement requires Rings";
            //        return response;
            //    }
            //    var approvedOrPendingRings = await RingsProvider.GetUnassignedPendingOrApproved( userIdForStatus, cancellationToken );
            //    if ( approvedOrPendingRings.Count( c => rankToUpdate.Rings.Contains( c.RingId ) ) != rankToUpdate.Rings.Count() )
            //    {
            //        response.Error = "One or more of the selected rings have already been used or are no longer available for assignement. Refresh the page to get fresh lists.";
            //        return response;
            //    }
            //}

            response = await _rankStatusProvider.RecordCompletionAsync( rankToUpdate, userIdForStatus, cancellationToken );
            return response;
        }

        public async Task<List<Guid>> UploadAttachmentsForRankReq( Guid rankId, Guid reqId, IEnumerable<MultipartFileData> fileData, Guid userIdForStatuses, CancellationToken cancellationToken )
        {
            var result = new List<Guid>();
            var requirement = await _rankRequirementProvider.GetRequirementAsync( rankId, reqId, cancellationToken );
            var rank = await _ranksProvider.GetAsync( requirement.RankId, cancellationToken );
            if ( await RanksProviderHelpers.AllPreviousRanksComplete( rankId, userIdForStatuses, cancellationToken ) )
            {
                var i = 0;
                foreach ( var fd in fileData )
                {
                    var fileName = $"{rank.Name}_{requirement.Id.ToString()}_{userIdForStatuses}_{i}";
                    await _rankStatusProvider.UploadProofOfCompletionAsync( fileName, fd.Extension, fd.Content, fd.ContentDisposition.DispositionType.Value, cancellationToken );
                    result.Add( await _rankStatusProvider.RecordProofOfCompletionDocumentAsync( requirement.Id, userIdForStatuses, fileName, fd.Extension, cancellationToken ) );
                    i++;
                }
            }
            return result;
        }
    }
}
