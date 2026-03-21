using System;
using EveOnline.Industry.Infrastructure.Local;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;

namespace EveOnline.Industry.Startup;

public static class DatabaseInitializer
{
    public static void Initialize(IServiceProvider provider)
    {
        // Run EF migration strategy for local DB
        var dbContext = provider.GetRequiredService<LocalDbContext>();
        var dbCreator = dbContext.GetService<IRelationalDatabaseCreator>();
        var strategy = dbContext.Database.CreateExecutionStrategy();

        strategy.Execute("Fake State", (context, state) =>
        {
            if (dbCreator.Exists())
            {
                context.Database.Migrate();
                return true;
            }

            dbCreator.Create();
            context.Database.Migrate();
            return true;
        }, null);

        // Apply SQLite PRAGMAs for local DB (WAL, cache, mmap, etc.)
        var localConnection = (SqliteConnection)dbContext.Database.GetDbConnection();
        localConnection.Open();
        SqlitePragmas.ApplyLocalDbPragmas(localConnection);

        // Fix NodaTime Instant columns that were stored with ISO 8601 'T' format
        // instead of SQLite-compatible space format expected by EntityFrameworkCore.Sqlite.NodaTime
        FixNodaTimeInstantFormat(localConnection);

        // Apply read-only PRAGMAs for SDE database
        var sdeContext = provider.GetRequiredService<EveOnline.Industry.StaticData.Infrastructure.EveOnlineDbContext>();
        var sdeConnection = (SqliteConnection)sdeContext.Database.GetDbConnection();
        sdeConnection.Open();
        SqlitePragmas.ApplySdeReadOnlyPragmas(sdeConnection);
    }

    private static void FixNodaTimeInstantFormat(SqliteConnection connection)
    {
        // Replaces 'T' with ' ' and strips trailing 'Z' in Instant columns
        // so they match the 'uuuu-MM-dd HH:mm:ss' format expected by EF NodaTime.
        string[] fixups =
        [
            "UPDATE structure_markets SET SyncedAt = REPLACE(REPLACE(SyncedAt, 'T', ' '), 'Z', '') WHERE SyncedAt LIKE '%T%'",
            "UPDATE structure_markets SET created_at = REPLACE(REPLACE(created_at, 'T', ' '), 'Z', '') WHERE created_at LIKE '%T%'",
            "UPDATE structure_markets SET updated_at = REPLACE(REPLACE(updated_at, 'T', ' '), 'Z', '') WHERE updated_at LIKE '%T%'",
            "UPDATE market_items SET created_at = REPLACE(REPLACE(created_at, 'T', ' '), 'Z', '') WHERE created_at LIKE '%T%'",
            "UPDATE market_items SET updated_at = REPLACE(REPLACE(updated_at, 'T', ' '), 'Z', '') WHERE updated_at LIKE '%T%'",
            "UPDATE order_infos SET created_at = REPLACE(REPLACE(created_at, 'T', ' '), 'Z', '') WHERE created_at LIKE '%T%'",
            "UPDATE order_infos SET updated_at = REPLACE(REPLACE(updated_at, 'T', ' '), 'Z', '') WHERE updated_at LIKE '%T%'",
            // Auth token Instant columns
            "UPDATE [user] SET token_expired_at = REPLACE(REPLACE(token_expired_at, 'T', ' '), 'Z', '') WHERE token_expired_at LIKE '%T%'",
            "UPDATE [user] SET token_issued_at = REPLACE(REPLACE(token_issued_at, 'T', ' '), 'Z', '') WHERE token_issued_at LIKE '%T%'",
            "UPDATE [user] SET created_at = REPLACE(REPLACE(created_at, 'T', ' '), 'Z', '') WHERE created_at LIKE '%T%'",
            "UPDATE [user] SET updated_at = REPLACE(REPLACE(updated_at, 'T', ' '), 'Z', '') WHERE updated_at LIKE '%T%'",
            // Characters Instant columns
            "UPDATE characters SET created_at = REPLACE(REPLACE(created_at, 'T', ' '), 'Z', '') WHERE created_at LIKE '%T%'",
            "UPDATE characters SET updated_at = REPLACE(REPLACE(updated_at, 'T', ' '), 'Z', '') WHERE updated_at LIKE '%T%'",
        ];

        foreach (var sql in fixups)
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = sql;
            cmd.ExecuteNonQuery();
        }
    }
}
