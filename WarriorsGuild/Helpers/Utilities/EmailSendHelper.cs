using WarriorsGuild.Email;

namespace WarriorsGuild.Helpers.Utilities
{
    public interface IEmailSendHelper
    {
        Task<bool> TrySendAsync( string subject, string? body, string? emailAddress, EmailView view, string failureMessage, CancellationToken cancellationToken );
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

        public async Task<bool> TrySendAsync( string subject, string? body, string? emailAddress, EmailView view, string failureMessage, CancellationToken cancellationToken )
        {
            try
            {
                await emailProvider.SendAsync( subject, body, emailAddress, view, cancellationToken );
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
