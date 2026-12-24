#nullable enable
using System;
using System.Text.RegularExpressions;

using LogBook.Core.Data;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace LogBook.Tests.Import.TestSupport
{
    /// <summary>
    /// One SQLite in-memory database per test. It lives as long as the connection stays open, and every context
    /// created here shares it, so a test can write through one context and verify through another.
    /// </summary>
    public sealed class TestDatabase : IDisposable
    {
        private readonly SqliteConnection _connection;

        public TestDatabase()
        {
            _connection = new SqliteConnection("Data Source=:memory:");
            _connection.Open();

            using var db = CreateContext();
            // The model is written for SQL Server/MySQL. SQLite rejects "nvarchar(max)" in CREATE TABLE, and its
            // index names are database-wide where the model reuses one name (e.g. "IDX_BoatTypeId") on several tables.
            var script = db.Database.GenerateCreateScript().Replace("nvarchar(max)", "TEXT", StringComparison.OrdinalIgnoreCase);
            script = Regex.Replace(script, "CREATE (UNIQUE )?INDEX \"([^\"]+)\" ON \"([^\"]+)\"",
                m => $"CREATE {m.Groups[1].Value}INDEX \"{m.Groups[3].Value}_{m.Groups[2].Value}\" ON \"{m.Groups[3].Value}\"");
            db.Database.ExecuteSqlRaw(script);
        }

        /// <summary>The open connection, for hosts that register their own context against this database.</summary>
        public SqliteConnection Connection => _connection;

        public LogBookContext CreateContext() =>
            new(new DbContextOptionsBuilder<LogBookContext>().UseSqlite(_connection).Options);

        public void Dispose() => _connection.Dispose();
    }
}
