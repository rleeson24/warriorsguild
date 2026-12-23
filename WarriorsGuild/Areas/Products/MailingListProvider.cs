using System.Net.Mail;
using WarriorsGuild.Data.Models;
using WarriorsGuild.DataAccess;
using WarriorsGuild.Email;
using WarriorsGuild.Models;
using WarriorsGuild.Providers;

namespace WarriorsGuild.Areas.Products
{
    public class MailingListProvider : IMailingListProvider
    {
        private IMailingListRepository _mailingListRepository;
        private IQueryableExecutor _queries;
        private IUnitOfWork _uow;
        private IEmailProvider EmailProvider { get; }

        public MailingListProvider( IMailingListRepository mailingListRepository, IQueryableExecutor queries, IUnitOfWork uow, IEmailProvider emailProvider )
        {
            _mailingListRepository = mailingListRepository;
            _queries = queries;
            _uow = uow;
            EmailProvider = emailProvider;
        }

        public async Task<IEnumerable<MailingListEntry>> GetMailingList( CancellationToken cancellationToken )
        {
            return await _queries.ToArrayAsync( _mailingListRepository.MailingList, cancellationToken );
        }

        public Task<MailingListEntry> GetMailingListEntry( string id, CancellationToken cancellationToken )
        {
            return _mailingListRepository.FindAsync( id, cancellationToken );
        }

        public Task<MailingListEntry> GetMailingListEntryByEmail( string emailAddress, CancellationToken cancellationToken )
        {
            return _queries.FirstOrDefaultAsync( _mailingListRepository.MailingList.Where( m => m.EmailAddress == emailAddress ), cancellationToken );
        }

        public async Task<MailingListEntry> PutMailingListEntry( string id, MailingListEntry mailingListEntry, CancellationToken cancellationToken )
        {
            _mailingListRepository.Update( mailingListEntry );

            try
            {
                await _uow.SaveChangesAsync( cancellationToken );
            }
            catch ( Exception )
            {
                if ( !await MailingListEntryExists( id, cancellationToken ) )
                {
                    throw new ConflictException();
                }
                else
                {
                    throw;
                }
            }

            return mailingListEntry;
        }

        public async Task<MailingListEntry> PostMailingListEntry( MailingListEntry mailingListEntry, CancellationToken cancellationToken )
        {
            _mailingListRepository.Add( mailingListEntry );

            try
            {
                await _uow.SaveChangesAsync( cancellationToken );
            }
            catch ( Exception )
            {
                if ( await MailingListEntryExists( mailingListEntry.EmailAddress, cancellationToken ) )
                {
                    throw new ConflictException();
                }
                else
                {
                    throw;
                }
            }

            return mailingListEntry;
        }

        public async Task DeleteMailingListEntry( MailingListEntry entry, CancellationToken cancellationToken )
        {
            entry.Subscribed = false;
            _mailingListRepository.Update( entry );
            await _uow.SaveChangesAsync( cancellationToken );
        }


        public async Task<PostFreeReportResponse> PostFreeReportRequest( string emailAddress, CancellationToken cancellationToken )
        {
            var response = new PostFreeReportResponse();

            var mailingListEntry = new MailingListEntry( new MailAddress( emailAddress ), true );
            _mailingListRepository.Add( mailingListEntry );
            await _uow.SaveChangesAsync( cancellationToken );

            await SendReport( emailAddress, mailingListEntry, cancellationToken );
            return response;
        }


        public async Task<PostFreeReportResponse> PostFreeReportRequest( MailingListEntry entry, CancellationToken cancellationToken )
        {
            var response = new PostFreeReportResponse();
            await SendReport( entry.EmailAddress, entry, cancellationToken );
            return response;
        }

        private async Task SendReport( string emailAddress, MailingListEntry mailingListEntry, CancellationToken cancellationToken )
        {
            var message = new EmailMessage();
            message.DisplayName = emailAddress;
            message.Recipients = new[] { emailAddress };
            message.Subject = "Warrior's Guild - Free Report";
            message.TextBody = "You must have an HTML compatible email client to view the report";
            message.HtmlBody = await EmailProvider.RenderEmailViewToStringAsync( EmailView.FreeReport, null, cancellationToken );
            await EmailProvider.SendAsync( message, cancellationToken );
            mailingListEntry.FreeReportSent = true;
            _mailingListRepository.Update( mailingListEntry );
            await _uow.SaveChangesAsync( cancellationToken );
        }


        public async Task Unsubscribe( string emailAddress, CancellationToken cancellationToken )
        {
            var entry = await _queries.FirstOrDefaultAsync( _mailingListRepository.MailingList.Where( e => e.EmailAddress.ToLower() == emailAddress.ToLower() ), cancellationToken );
            if ( entry != null )
            {
                entry.Subscribed = false;
                _mailingListRepository.Update( entry );
                await _uow.SaveChangesAsync( cancellationToken );
            }
        }

        private Task<bool> MailingListEntryExists( string id, CancellationToken cancellationToken )
        {
            return _queries.AnyAsync( _mailingListRepository.MailingList.Where( e => e.EmailAddress == id ), cancellationToken );
        }
    }
}
