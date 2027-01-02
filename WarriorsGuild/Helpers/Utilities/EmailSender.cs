using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using WarriorsGuild.Helpers.Utilities.Models;

namespace WarriorsGuild.Helpers.Utilities
{
    public interface IEmailSender
    {
        void SendEmail( Message message );
        Task SendEmailAsync( Message message, CancellationToken cancellationToken );
    }

    public class EmailSender : Microsoft.AspNetCore.Identity.UI.Services.IEmailSender, IEmailSender
    {
        private const int SmtpTimeoutMilliseconds = 15000;

        private readonly EmailConfiguration _emailConfig;
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<EmailSender> _logger;

        public EmailSender( EmailConfiguration emailConfig, IWebHostEnvironment environment, ILogger<EmailSender> logger )
        {
            _emailConfig = emailConfig;
            _environment = environment;
            _logger = logger;
        }

        public void SendEmail( Message message )
        {
            var emailMessage = CreateEmailMessage( message );

            Send( emailMessage );
        }
        public async Task SendEmailAsync( Message message, CancellationToken cancellationToken )
        {
            var mailMessage = CreateEmailMessage( message );
            await SendAsync( mailMessage, cancellationToken );
        }

        public Task SendEmailAsync( string email, string subject, string htmlMessage )
        {
            return SendEmailAsync( email, subject, htmlMessage, CancellationToken.None );
        }

        public async Task SendEmailAsync( string email, string subject, string htmlMessage, CancellationToken cancellationToken )
        {
            var message = new Message( new[] { email }, subject, htmlMessage, htmlMessage, Array.Empty<Attachment>() );
            var mailMessage = CreateEmailMessage( message );
            await SendAsync( mailMessage, cancellationToken );
        }

        private MimeMessage CreateEmailMessage( Message message )
        {
            var emailMessage = new MimeMessage();
            emailMessage.From.Add( message.From ?? new MailboxAddress( _emailConfig.FromName, _emailConfig.From ) );
            emailMessage.To.AddRange( message.To );
            emailMessage.Subject = message.Subject;
            emailMessage.Bcc.AddRange( message.Bcc );
            var bodyBuilder = new BodyBuilder
            {
                HtmlBody = message.HtmlContent ?? string.Format( "<h2 style='color:red;'>{0}</h2>", message.TextContent ),
                TextBody = message.TextContent
            };
            if ( message.Attachments != null && message.Attachments.Any() )
            {
                foreach ( var attachment in message.Attachments )
                {
                    bodyBuilder.Attachments.Add( attachment.Name, attachment.Content, ContentType.Parse( attachment.ContentType ) );
                }
            }
            emailMessage.Body = bodyBuilder.ToMessageBody();
            return emailMessage;
        }

        private void Send( MimeMessage mailMessage )
        {
            using ( var client = new SmtpClient() )
            {
                client.Timeout = SmtpTimeoutMilliseconds;
                try
                {
                    client.Connect( _emailConfig.SmtpServer, _emailConfig.Port, GetSecureSocketOptions() );
                    AuthenticateClient( client );

                    client.Send( mailMessage );
                }
                catch ( Exception ex )
                {
                    _logger.LogError( ex, "Failed to send email via SMTP" );
                    throw;
                }
                finally
                {
                    DisconnectQuietly( client );
                }
            }
        }
        private async Task SendAsync( MimeMessage mailMessage, CancellationToken cancellationToken )
        {
            using ( var client = new SmtpClient() )
            {
                client.Timeout = SmtpTimeoutMilliseconds;
                try
                {
                    var sslOptions = GetSecureSocketOptions();
                    // for demo-purposes, accept all ssl certificates (in case the server supports starttls)
                    if ( _environment.EnvironmentName != "Development" )
                    {
                        client.ServerCertificateValidationCallback = ( s, c, h, e ) => true;
                    }

                    await client.ConnectAsync( _emailConfig.SmtpServer, _emailConfig.Port, sslOptions, cancellationToken );
                    await AuthenticateClientAsync( client, cancellationToken );

                    await client.SendAsync( mailMessage, cancellationToken );
                }
                catch ( Exception ex )
                {
                    _logger.LogError( ex, "Failed to send email via SMTP" );
                    throw;
                }
                finally
                {
                    await DisconnectQuietlyAsync( client, cancellationToken );
                }
            }
        }

        private SecureSocketOptions GetSecureSocketOptions()
        {
            if ( _environment.EnvironmentName == "Development" )
            {
                return SecureSocketOptions.StartTlsWhenAvailable;
            }

            return SecureSocketOptions.SslOnConnect;
        }

        private bool ShouldAuthenticate()
        {
            return !string.IsNullOrWhiteSpace( _emailConfig.UserName );
        }

        private void AuthenticateClient( SmtpClient client )
        {
            if ( !ShouldAuthenticate() )
            {
                return;
            }

            RestrictAuthenticationMechanisms( client );
            if ( client.AuthenticationMechanisms.Contains( "PLAIN" ) )
            {
                client.Authenticate( new SaslMechanismPlain( _emailConfig.UserName, _emailConfig.Password ) );
                return;
            }
            if ( client.AuthenticationMechanisms.Contains( "LOGIN" ) )
            {
                client.Authenticate( new SaslMechanismLogin( _emailConfig.UserName, _emailConfig.Password ) );
                return;
            }

            client.Authenticate( _emailConfig.UserName, _emailConfig.Password );
        }

        private async Task AuthenticateClientAsync( SmtpClient client, CancellationToken cancellationToken )
        {
            if ( !ShouldAuthenticate() )
            {
                return;
            }

            RestrictAuthenticationMechanisms( client );
            if ( client.AuthenticationMechanisms.Contains( "PLAIN" ) )
            {
                await client.AuthenticateAsync( new SaslMechanismPlain( _emailConfig.UserName, _emailConfig.Password ), cancellationToken );
                return;
            }
            if ( client.AuthenticationMechanisms.Contains( "LOGIN" ) )
            {
                await client.AuthenticateAsync( new SaslMechanismLogin( _emailConfig.UserName, _emailConfig.Password ), cancellationToken );
                return;
            }

            await client.AuthenticateAsync( _emailConfig.UserName, _emailConfig.Password, cancellationToken );
        }

        private void RestrictAuthenticationMechanisms( SmtpClient client )
        {
            client.AuthenticationMechanisms.Remove( "XOAUTH2" );
            client.AuthenticationMechanisms.Remove( "NTLM" );
            client.AuthenticationMechanisms.Remove( "CRAM-MD5" );
            client.AuthenticationMechanisms.Remove( "DIGEST-MD5" );
        }

        private void DisconnectQuietly( SmtpClient client )
        {
            try
            {
                if ( client.IsConnected )
                {
                    client.Disconnect( client.IsAuthenticated );
                }
            }
            catch
            {
            }
        }

        private async Task DisconnectQuietlyAsync( SmtpClient client, CancellationToken cancellationToken )
        {
            try
            {
                if ( client.IsConnected )
                {
                    await client.DisconnectAsync( client.IsAuthenticated, cancellationToken );
                }
            }
            catch
            {
            }
        }
    }
}
