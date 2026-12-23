using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace WarriorsGuild.DataAccess
{
    public class QueryableExecutor : IQueryableExecutor
    {
        public Task<T[]> ToArrayAsync<T>( IQueryable<T> query, CancellationToken cancellationToken )
        {
            return query.ToArrayAsync( cancellationToken );
        }

        public Task<List<T>> ToListAsync<T>( IQueryable<T> query, CancellationToken cancellationToken )
        {
            return query.ToListAsync( cancellationToken );
        }

        public Task<T> FirstOrDefaultAsync<T>( IQueryable<T> query, CancellationToken cancellationToken )
        {
            return query.FirstOrDefaultAsync( cancellationToken );
        }

        public Task<T> SingleOrDefaultAsync<T>( IQueryable<T> query, CancellationToken cancellationToken )
        {
            return query.SingleOrDefaultAsync( cancellationToken );
        }

        public Task<T> SingleAsync<T>( IQueryable<T> query, CancellationToken cancellationToken )
        {
            return query.SingleAsync( cancellationToken );
        }

        public Task<T> FirstAsync<T>( IQueryable<T> query, CancellationToken cancellationToken )
        {
            return query.FirstAsync( cancellationToken );
        }

        public Task<bool> AnyAsync<T>( IQueryable<T> query, CancellationToken cancellationToken )
        {
            return query.AnyAsync( cancellationToken );
        }

        public Task<int> CountAsync<T>( IQueryable<T> query, CancellationToken cancellationToken )
        {
            return query.CountAsync( cancellationToken );
        }

        public Task<int> MaxAsync( IQueryable<int> query, CancellationToken cancellationToken )
        {
            return query.MaxAsync( cancellationToken );
        }
    }
}
