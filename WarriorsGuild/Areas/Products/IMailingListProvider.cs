using WarriorsGuild.Data.Models;
using WarriorsGuild.Models;

namespace WarriorsGuild.Areas.Products
{
    public interface IMailingListProvider
    {
        Task DeleteMailingListEntry( MailingListEntry entry, CancellationToken cancellationToken );
        Task<IEnumerable<MailingListEntry>> GetMailingList( CancellationToken cancellationToken );
        Task<MailingListEntry> GetMailingListEntry( string id, CancellationToken cancellationToken );
        Task<PostFreeReportResponse> PostFreeReportRequest( string emailAddress, CancellationToken cancellationToken );
        Task<PostFreeReportResponse> PostFreeReportRequest( MailingListEntry entry, CancellationToken cancellationToken );
        Task<MailingListEntry> PostMailingListEntry( MailingListEntry mailingListEntry, CancellationToken cancellationToken );
        Task<MailingListEntry> PutMailingListEntry( string id, MailingListEntry mailingListEntry, CancellationToken cancellationToken );
        Task Unsubscribe( string emailAddress, CancellationToken cancellationToken );
        Task<MailingListEntry> GetMailingListEntryByEmail( string emailAddress, CancellationToken cancellationToken );
    }
}