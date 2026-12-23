using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace WarriorsGuild.DataAccess
{
    public interface IQueryableExecutor
    {
        Task<T[]> ToArrayAsync<T>( IQueryable<T> query, CancellationToken cancellationToken );
        Task<List<T>> ToListAsync<T>( IQueryable<T> query, CancellationToken cancellationToken );
        Task<T> FirstOrDefaultAsync<T>( IQueryable<T> query, CancellationToken cancellationToken );
        Task<T> SingleOrDefaultAsync<T>( IQueryable<T> query, CancellationToken cancellationToken );
        Task<T> SingleAsync<T>( IQueryable<T> query, CancellationToken cancellationToken );
        Task<T> FirstAsync<T>( IQueryable<T> query, CancellationToken cancellationToken );
        Task<bool> AnyAsync<T>( IQueryable<T> query, CancellationToken cancellationToken );
        Task<int> CountAsync<T>( IQueryable<T> query, CancellationToken cancellationToken );
        Task<int> MaxAsync( IQueryable<int> query, CancellationToken cancellationToken );
    }
}
