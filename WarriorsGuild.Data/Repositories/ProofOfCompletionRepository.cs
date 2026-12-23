using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WarriorsGuild.DataAccess.Models;

namespace WarriorsGuild.DataAccess
{
    public interface IProofOfCompletionRepository
    {
        IQueryable<ProofOfCompletionAttachment> Attachments { get; }
        IQueryable<SingleUseFileDownloadKey> DownloadKeys { get; }
        void Add( ProofOfCompletionAttachment attachment );
        void Add( SingleUseFileDownloadKey key );
        void Remove( ProofOfCompletionAttachment attachment );
        void Remove( SingleUseFileDownloadKey key );
        void SetDeleted( object entity );
        Task<SingleUseFileDownloadKey> FindKeyAsync( Guid key, CancellationToken cancellationToken );
    }

    public class ProofOfCompletionRepository : IProofOfCompletionRepository
    {
        private readonly IGuildDbContext _dbContext;

        public ProofOfCompletionRepository( IGuildDbContext dbContext )
        {
            _dbContext = dbContext;
        }

        public IQueryable<ProofOfCompletionAttachment> Attachments { get { return _dbContext.ProofOfCompletionAttachments; } }
        public IQueryable<SingleUseFileDownloadKey> DownloadKeys { get { return _dbContext.SingleUseFileDownloadKey; } }

        public void Add( ProofOfCompletionAttachment attachment )
        {
            _dbContext.ProofOfCompletionAttachments.Add( attachment );
        }

        public void Add( SingleUseFileDownloadKey key )
        {
            _dbContext.SingleUseFileDownloadKey.Add( key );
        }

        public void Remove( ProofOfCompletionAttachment attachment )
        {
            _dbContext.ProofOfCompletionAttachments.Remove( attachment );
        }

        public void Remove( SingleUseFileDownloadKey key )
        {
            _dbContext.SingleUseFileDownloadKey.Remove( key );
        }

        public void SetDeleted( object entity )
        {
            _dbContext.SetDeleted( entity );
        }

        public Task<SingleUseFileDownloadKey> FindKeyAsync( Guid key, CancellationToken cancellationToken )
        {
            return _dbContext.SingleUseFileDownloadKey.FindAsync( new object[] { key }, cancellationToken ).AsTask();
        }
    }
}
