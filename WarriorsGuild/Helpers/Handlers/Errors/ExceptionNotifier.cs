using System.Security.Claims;
using WarriorsGuild.Email;

namespace WarriorsGuild.Helpers.Handlers.Errors
{
    public interface IExceptionNotifier
    {
        Task NotifyAsync( HttpContext httpContext, Exception exception, string path, string recipient, string requestId, CancellationToken cancellationToken );
    }

    public class ExceptionNotifier : IExceptionNotifier
    {
        private readonly HashSet<String> SensitiveHeaders = new HashSet<String>( StringComparer.OrdinalIgnoreCase )
        {
            "Authorization",
            "Cookie",
            "x-xsrf-token"
        };

        private readonly IEmailProvider emailProvider;
        private readonly ILogger<ExceptionNotifier> _logger;

        public ExceptionNotifier( IEmailProvider emailProvider, ILogger<ExceptionNotifier> logger )
        {
            this.emailProvider = emailProvider;
            _logger = logger;
        }

        public async Task NotifyAsync( HttpContext httpContext, Exception exception, string path, string recipient, string requestId, CancellationToken cancellationToken )
        {
            _logger.LogError( exception, "Unhandled exception processing {Path}", path );

            try
            {
                var headers = FormatHeaders( httpContext.Request.Headers );
                var message = new EmailMessage();
                message.Recipients = new[] { recipient };
                message.Subject = "Exception Occurred in WarriorsGuild - Application_Error";
                message.TextBody = $@"Unhandled exception processing: {exception}

{Environment.NewLine}{String.Join( Environment.NewLine, headers )}

UserId: {httpContext.User.FindFirstValue( claimType: "sub" )}
RequestId: {requestId}";
                message.HtmlBody = await emailProvider.RenderEmailViewToStringAsync( EmailView.Generic, message.TextBody, cancellationToken );

                await emailProvider.SendAsync( message, cancellationToken );
            }
            catch ( Exception notifyEx )
            {
                _logger.LogError( notifyEx, "Failed to send exception notification email" );
            }
        }

        private List<String> FormatHeaders( IHeaderDictionary headersRaw )
        {
            var headers = new List<String>();
            foreach ( var key in headersRaw.Keys )
            {
                var value = SensitiveHeaders.Contains( key ) ? "[redacted]" : String.Join( ",", headersRaw[ key ] );
                headers.Add( $"{key}: {value}" );
            }
            return headers;
        }
    }
}
