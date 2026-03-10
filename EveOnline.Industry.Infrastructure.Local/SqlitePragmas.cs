using Microsoft.Data.Sqlite;

namespace EveOnline.Industry.Infrastructure.Local;

/// <summary>
/// Applies performance-tuned PRAGMA settings to SQLite connections.
/// </summary>
public static class SqlitePragmas
{
    /// <summary>
    /// Applies PRAGMAs for the local read-write database:
    /// WAL mode, relaxed sync, busy timeout, large cache, memory temp store, mmap I/O.
    /// </summary>
    public static void ApplyLocalDbPragmas(SqliteConnection connection)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            PRAGMA journal_mode = WAL;
            PRAGMA synchronous = NORMAL;
            PRAGMA busy_timeout = 5000;
            PRAGMA cache_size = -20000;
            PRAGMA temp_store = MEMORY;
            PRAGMA mmap_size = 268435456;
            PRAGMA foreign_keys = ON;
            """;
        cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// Applies PRAGMAs for the read-only SDE database:
    /// No journal, no sync, large cache, aggressive mmap, query-only mode.
    /// </summary>
    public static void ApplySdeReadOnlyPragmas(SqliteConnection connection)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            PRAGMA journal_mode = OFF;
            PRAGMA synchronous = OFF;
            PRAGMA cache_size = -50000;
            PRAGMA mmap_size = 1073741824;
            PRAGMA temp_store = MEMORY;
            PRAGMA query_only = ON;
            """;
        cmd.ExecuteNonQuery();
    }
}
