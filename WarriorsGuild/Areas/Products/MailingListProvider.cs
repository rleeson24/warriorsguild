using Microsoft.EntityFrameworkCore;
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
        private IGuildDbContext _guildDbContext;
        private IEmailProvider EmailProvider { get; }

        public MailingListProvider( IGuildDbContext guildDbContext, IEmailProvider emailProvider )
        {
            _guildDbContext = guildDbContext;
            EmailProvider = emailProvider;
        }

        public IQueryable<MailingListEntry> GetMailingList()
        {
            return _guildDbContext.MailingList.AsNoTracking();
        }

        public async Task<MailingListEntry> GetMailingListEntry( string id, CancellationToken cancellationToken )
        {
            return await _guildDbContext.MailingList.FindAsync( new object[] { id }, cancellationToken );
        }

        public async Task<MailingListEntry> GetMailingListEntryByEmail( string emailAddress, CancellationToken cancellationToken )
        {
            return await _guildDbContext.MailingList.FirstOrDefaultAsync( m => m.EmailAddress == emailAddress, cancellationToken );
        }

        public async Task<MailingListEntry> PutMailingListEntry( string id, MailingListEntry mailingListEntry, CancellationToken cancellationToken )
        {
            _guildDbContext.Entry( mailingListEntry ).State = EntityState.Modified;

            try
            {
                await _guildDbContext.SaveChangesAsync( cancellationToken );
            }
            catch ( DbUpdateConcurrencyException )
            {
                if ( !MailingListEntryExists( id ) )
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
            _guildDbContext.MailingList.Add( mailingListEntry );

            try
            {
                await _guildDbContext.SaveChangesAsync( cancellationToken );
            }
            catch ( DbUpdateException )
            {
                if ( MailingListEntryExists( mailingListEntry.EmailAddress ) )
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
            _guildDbContext.Entry( entry ).CurrentValues.SetValues( new { Subscribed = false } );
            await _guildDbContext.SaveChangesAsync( cancellationToken );
        }


        public async Task<PostFreeReportResponse> PostFreeReportRequest( string emailAddress, CancellationToken cancellationToken )
        {
            var response = new PostFreeReportResponse();

            var mailingListEntry = new MailingListEntry( new MailAddress( emailAddress ), true );
            _guildDbContext.MailingList.Add( mailingListEntry );
            _guildDbContext.SaveChanges();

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
            _guildDbContext.Entry( mailingListEntry ).Entity.FreeReportSent = true;
            _guildDbContext.SaveChanges();
        }


        public async Task Unsubscribe( string emailAddress, CancellationToken cancellationToken )
        {
            var entry = await _guildDbContext.MailingList.FirstOrDefaultAsync( e => e.EmailAddress.ToLower() == emailAddress.ToLower(), cancellationToken );
            if ( entry != null )
            {
                _guildDbContext.Entry( entry ).Entity.Subscribed = false;
                await _guildDbContext.SaveChangesAsync( cancellationToken );
            }
        }

        private bool MailingListEntryExists( string id )
        {
            return _guildDbContext.MailingList.AsNoTracking().Count( e => e.EmailAddress == id ) > 0;
        }
    }
}