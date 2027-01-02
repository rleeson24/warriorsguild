using Microsoft.AspNetCore.Mvc;
using WarriorsGuild.Data.Models;
using WarriorsGuild.Providers;

namespace WarriorsGuild.Areas.Products.Controllers
{
    [ApiController]
    [Route( "api/MailingList" )]
    [IgnoreAntiforgeryToken]
    public class MailingListEntriesController : ControllerBase
    {
        private IMailingListProvider _mailingListProvider;
        private IMailingListProvider Provider
        { get { return _mailingListProvider; } }

        public MailingListEntriesController( IMailingListProvider mailingListProvider )
        {
            _mailingListProvider = mailingListProvider;
        }

        // GET: api/MailingListEntries
        [HttpGet]
        public async Task<ActionResult<IEnumerable<MailingListEntry>>> GetMailingList( CancellationToken cancellationToken )
        {
            return Ok( await Provider.GetMailingList( cancellationToken ) );
        }

        // GET: api/MailingListEntries/5
        [HttpGet( "{id}" )]
        public async Task<ActionResult<MailingListEntry>> GetMailingListEntry( string id, CancellationToken cancellationToken )
        {
            var mailingListEntry = await Provider.GetMailingListEntry( id, cancellationToken );
            if ( mailingListEntry == null )
            {
                return NotFound();
            }

            return Ok( mailingListEntry );
        }

        // PUT: api/MailingListEntries/5
        [HttpPut( "{id}" )]
        public async Task<ActionResult> PutMailingListEntry( string id, MailingListEntry mailingListEntry, CancellationToken cancellationToken )
        {
            if ( !ModelState.IsValid )
            {
                return BadRequest( new ValidationProblemDetails( ModelState ) );
            }

            if ( id != mailingListEntry.EmailAddress )
            {
                return BadRequest( new ProblemDetails { Detail = "The id does not match the mailing list entry.", Status = StatusCodes.Status400BadRequest, Title = "Bad Request" } );
            }

            MailingListEntry result;
            try
            {
                result = await Provider.PutMailingListEntry( id, mailingListEntry, cancellationToken );
            }
            catch ( ConflictException )
            {
                return Conflict();
            }

            return NoContent();
        }

        // POST: api/MailingListEntries
        [HttpPost]
        public async Task<ActionResult<MailingListEntry>> PostMailingListEntry( MailingListEntry mailingListEntry, CancellationToken cancellationToken )
        {
            if ( !ModelState.IsValid )
            {
                return BadRequest( new ValidationProblemDetails( ModelState ) );
            }

            MailingListEntry result;
            try
            {
                result = await Provider.PostMailingListEntry( mailingListEntry, cancellationToken );
            }
            catch ( ConflictException )
            {
                return Conflict();
            }

            return CreatedAtRoute( "DefaultApi", new { id = result.EmailAddress }, result );
        }

        // DELETE: api/MailingListEntries/5
        [HttpDelete]
        public async Task<ActionResult<MailingListEntry>> DeleteMailingListEntry( string id, CancellationToken cancellationToken )
        {
            var entry = await Provider.GetMailingListEntry( id, cancellationToken );
            if ( entry == null )
            {
                return NotFound();
            }

            await Provider.DeleteMailingListEntry( entry, cancellationToken );
            return Ok();
        }


        [HttpPost( "RequestFreeReport" )]
        public async Task<ActionResult> PostFreeReportRequest( [FromBody] string emailAddress, CancellationToken cancellationToken )
        {
            var entry = await Provider.GetMailingListEntryByEmail( emailAddress.ToLower(), cancellationToken );
            if ( entry == null )
            {
                try
                {
                    await Provider.PostFreeReportRequest( emailAddress, cancellationToken );
                }
                catch ( FormatException )
                {
                    return BadRequest( new ProblemDetails { Detail = "Please enter an email address in a valid format!", Status = StatusCodes.Status400BadRequest, Title = "Bad Request" } );
                }

                return Ok();
            }
            else if ( !entry.FreeReportSent )
            {
                await Provider.PostFreeReportRequest( entry, cancellationToken );
                return Ok();
            }
            return Conflict();
        }


        [HttpPost( "Unsubscribe" )]
        public async Task<ActionResult> Unsubscribe( string emailAddress, CancellationToken cancellationToken )
        {
            await Provider.Unsubscribe( emailAddress.ToLower(), cancellationToken );
            return Ok();
        }
    }
}