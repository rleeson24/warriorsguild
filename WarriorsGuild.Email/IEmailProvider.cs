using System.Collections.Generic;
using System.Threading.Tasks;
using System.Threading;

namespace WarriorsGuild.Email
{
    public interface IEmailProvider
    {
        Task<string> RenderEmailViewToStringAsync( EmailView partial, string model, CancellationToken cancellationToken );
        Task SendAsync( EmailMessage message, CancellationToken cancellationToken );
        Task SendAsync( string subject, string body, EmailView view, CancellationToken cancellationToken );
        Task SendAsync( string subject, string body, string emailAddress, EmailView view, CancellationToken cancellationToken );
        Task SendAsync( string subject, string body, IEnumerable<string> emailAddresses, EmailView view, CancellationToken cancellationToken );
    }
}