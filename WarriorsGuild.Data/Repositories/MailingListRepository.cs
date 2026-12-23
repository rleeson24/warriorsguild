using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.Data.Models;

namespace WarriorsGuild.DataAccess
{
    public interface IMailingListRepository
    {
        IQueryable<MailingListEntry> MailingList { get; }
        void Add( MailingListEntry entry );
        void Update( MailingListEntry entry );
        Task<MailingListEntry> FindAsync( string emailAddress, CancellationToken cancellationToken );
    }

    public class MailingListRepository : IMailingListRepository
    {
        private readonly IGuildDbContext _dbContext;

        public MailingListRepository( IGuildDbContext dbContext )
        {
            _dbContext = dbContext;
        }

        public IQueryable<MailingListEntry> MailingList { get { return _dbContext.MailingList; } }

        public void Add( MailingListEntry entry )
        {
            _dbContext.MailingList.Add( entry );
        }

        public void Update( MailingListEntry entry )
        {
            _dbContext.Entry( entry ).State = EntityState.Modified;
        }

        public Task<MailingListEntry> FindAsync( string emailAddress, CancellationToken cancellationToken )
        {
            return _dbContext.MailingList.FindAsync( new object[] { emailAddress }, cancellationToken ).AsTask();
        }
    }
}
