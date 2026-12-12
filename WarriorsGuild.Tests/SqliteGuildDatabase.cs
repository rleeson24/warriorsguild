using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System;
using WarriorsGuild.DataAccess;

namespace WarriorsGuild.Tests
{
    public sealed class SqliteGuildDatabase : IDisposable
    {
        private readonly SqliteConnection _connection;

        public ApplicationDbContext Context { get; }

        public SqliteGuildDatabase()
        {
            _connection = new SqliteConnection( "Data Source=:memory:" );
            _connection.Open();
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlite( _connection )
                .Options;
            Context = new ApplicationDbContext( options );
            Context.Database.EnsureCreated();
        }

        public void Dispose()
        {
            Context.Dispose();
            _connection.Dispose();
        }
    }
}
