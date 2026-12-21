using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Diagnostics;
using WarriorsGuild.Helpers.Handlers.Errors.Models;

namespace WarriorsGuild.Helpers.Handlers.Errors
{
    public class HttpResponseExceptionFilter : IAsyncExceptionFilter, IOrderedFilter
    {
        private readonly IExceptionNotifier exceptionNotifier;
        private readonly IWebHostEnvironment env;

        public HttpResponseExceptionFilter( IExceptionNotifier exceptionNotifier, IWebHostEnvironment env )
        {
            this.exceptionNotifier = exceptionNotifier;
            this.env = env;
        }
        public int Order { get; } = int.MaxValue - 10;

        public void OnActionExecuting( ActionExecutingContext context ) { }


        public async Task OnExceptionAsync( ExceptionContext context )
        {
            if ( context.Exception is OperationCanceledException && context.HttpContext.RequestAborted.IsCancellationRequested )
            {
                return;
            }

            if ( context.Exception != null )
            {
                var requestId = Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;
                await exceptionNotifier.NotifyAsync( context.HttpContext, context.Exception, context.HttpContext.Request.Path, "tech@warriorsguild.com", requestId, context.HttpContext.RequestAborted );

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
    }
}
