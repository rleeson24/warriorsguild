using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Security.Claims;
using WarriorsGuild.Email;
using WarriorsGuild.Helpers.Handlers.Errors.Models;

namespace WarriorsGuild.Helpers.Handlers.Errors
{
    public class HttpResponseExceptionFilter : IAsyncExceptionFilter, IOrderedFilter
    {
        private static readonly HashSet<String> SensitiveHeaders = new HashSet<String>( StringComparer.OrdinalIgnoreCase )
        {
            "Authorization",
            "Cookie",
            "x-xsrf-token"
        };

        private readonly IEmailProvider emailProvider;
        private readonly ILogger<HttpResponseExceptionFilter> _logger;
        private readonly IWebHostEnvironment env;

        public HttpResponseExceptionFilter( IEmailProvider emailProvider, ILogger<HttpResponseExceptionFilter> logger, IWebHostEnvironment env )
        {
            this.emailProvider = emailProvider;
            _logger = logger;
            this.env = env;
        }
        public int Order { get; } = int.MaxValue - 10;

        public void OnActionExecuting( ActionExecutingContext context ) { }


        public async Task OnExceptionAsync( ExceptionContext context )
        {
            if ( context.Exception != null )
            {
                Exception ex = context.Exception;
                _logger.LogError( ex, "Unhandled exception processing {Path}", context.HttpContext.Request.Path );

                try
                {
                    var headers = FormatHeaders( context.HttpContext.Request.Headers );
                    var message = new EmailMessage();
                    message.Recipients = new[] { "tech@warriorsguild.com" };
                    message.Subject = "Exception Occurred in WarriorsGuild - Application_Error";
                    message.TextBody = $@"Unhandled exception processing: {ex}

{Environment.NewLine}{String.Join( Environment.NewLine, headers )}

UserId: {context.HttpContext.User.FindFirstValue( claimType: "sub" )}";
                    message.HtmlBody = await emailProvider.RenderEmailViewToStringAsync( EmailView.Generic, message.TextBody );

                    await emailProvider.SendAsync( message );
                }
                catch ( Exception notifyEx )
                {
                    _logger.LogError( notifyEx, "Failed to send exception notification email" );
                }

                var statusCode = 500;
                if ( context.Exception is HttpResponseException exception )
                {
                    statusCode = exception.Status;
                }
                if ( env.IsDevelopment() )
                {
                    context.Result = new ObjectResult( context.Exception )
                    {
                        StatusCode = statusCode,
                    };
                }
                else
                {
                    context.Result = new ObjectResult( null )
                    {
                        StatusCode = statusCode
                    };
                }
                context.ExceptionHandled = true;
            }
        }

        private static List<String> FormatHeaders( IHeaderDictionary headersRaw )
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
