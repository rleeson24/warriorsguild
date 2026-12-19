using WarriorsGuild.Email;

namespace WarriorsGuild.Helpers.Utilities
{
    public interface IEmailSendHelper
    {
        Task<bool> TrySendAsync( string subject, string? body, string? emailAddress, EmailView view, string failureMessage );
    }

    public class EmailSendHelper : IEmailSendHelper
    {
        private readonly IEmailProvider emailProvider;
        private readonly ILogger<EmailSendHelper> _logger;

        public EmailSendHelper( IEmailProvider emailProvider, ILogger<EmailSendHelper> logger )
        {
            this.emailProvider = emailProvider;
            _logger = logger;
        }

        public async Task<bool> TrySendAsync( string subject, string? body, string? emailAddress, EmailView view, string failureMessage )
        {
            try
            {
                await emailProvider.SendAsync( subject, body, emailAddress, view );
                return true;
            }
            catch ( Exception ex )
            {
                _logger.LogError( ex, failureMessage );
                return false;
            }
        }
    }
}
