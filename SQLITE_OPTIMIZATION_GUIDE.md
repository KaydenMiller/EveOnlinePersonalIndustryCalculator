# SQLite Optimization Guide for EPIC

Targeted strategies for the EPIC application's SQLite performance issues, organized by impact and implementation effort.

---

## 1. WAL Mode (Highest Impact, Lowest Effort)

SQLite's default journal mode is `DELETE`, which locks the entire database during writes. WAL (Write-Ahead Logging) allows concurrent readers during writes — this is likely the single biggest improvement available.

### Implementation

Set WAL mode on both `localdata.db` and `esicache.db` at connection open. It persists in the database file, but setting it every startup is safe and idempotent.

```csharp
// In your LocalDbContext OnConfiguring or after opening
protected override void OnConfiguring(DbContextOptionsBuilder options)
{
    options.UseSqlite(connectionString, sqliteOptions =>
    {
        sqliteOptions.CommandTimeout(30);
    });
}

// After context creation / migration, execute:
context.Database.ExecuteSqlRaw("PRAGMA journal_mode=WAL;");
context.Database.ExecuteSqlRaw("PRAGMA synchronous=NORMAL;");  // Safe with WAL
context.Database.ExecuteSqlRaw("PRAGMA busy_timeout=5000;");
```

Or at the ADO.NET level for non-EF connections:

```csharp
using var connection = new SqliteConnection(connString);
connection.Open();
using var cmd = connection.CreateCommand();
cmd.CommandText = @"
    PRAGMA jovvurnal_mode=WAL;
    PRAGMA synchronous=NORMAL;
    PRAGMA busy_timeout=5000;
";
cmd.ExecuteNonQuery();
```

### Why This Matters for EPIC

- `MarketSyncService` writes market data while the UI reads item summaries and order details. Without WAL, these block each other.
- `ReplaceAsync` bulk operations lock the database for the entire transaction duration. With WAL, reads continue unblocked during the replace.
- The ESI cache database (`esicache.db`) has frequent small writes (cache entries) concurrent with reads — WAL eliminates this contention.

### WAL Caveats

- WAL creates two additional files: `localdata.db-wal` and `localdata.db-shm`. These must travel with the database file. Not an issue for your app since these are in the app's data directory.
- WAL can grow large during long write transactions. Call `PRAGMA wal_checkpoint(TRUNCATE)` periodically (e.g., after `MarketSyncService` completes a full sync).

---

## 2. Connection Strategy

### The Problem

EF Core with SQLite defaults to a single connection that gets reused. Combined with SQLite's threading model, this serializes everything and creates contention between your UI reads and sync writes.

### Separate Read and Write Connections

Register two `LocalDbContext` configurations — one for writes (used by `MarketSyncService`, `CharacterRepository` writes) and one for reads (used by UI queries).

```csharp
// In DI registration (App.axaml.cs)
services.AddDbContext<LocalDbContext>(options =>
    options.UseSqlite("Data Source=localdata.db"), 
    ServiceLifetime.Transient);  // Transient = new connection per resolve

// Or explicitly register named factories:
services.AddKeyedScoped<LocalDbContext>("writer", (sp, key) =>
{
    var options = new DbContextOptionsBuilder<LocalDbContext>()
        .UseSqlite("Data Source=localdata.db")
        .Options;
    return new LocalDbContext(options);
});

services.AddKeyedScoped<LocalDbContext>("reader", (sp, key) =>
{
    var options = new DbContextOptionsBuilder<LocalDbContext>()
        .UseSqlite("Data Source=localdata.db;Mode=ReadOnly")
        .Options;
    return new LocalDbContext(options);
});
```

### Why ReadOnly Connections Matter

`Mode=ReadOnly` in the connection string tells SQLite this connection will never write. Combined with WAL mode, multiple read-only connections can operate simultaneously without any locking. This directly addresses the scenario where `GetItemSummariesAsync` and `GetOrdersForTypeAsync` block while `ReplaceAsync` is running.

### Connection Pooling with Microsoft.Data.Sqlite

`Microsoft.Data.Sqlite` pools connections by default (keyed on connection string). This is generally fine, but be aware:

- Pooled connections retain PRAGMA settings from previous use
- `SqliteConnection.ClearPool()` / `ClearAllPools()` available if needed
- For read-only connections, pooling works well since WAL readers don't interfere

---

## 3. PRAGMA Tuning

Apply these PRAGMAs on every connection open. The combination below is safe with WAL mode.

```csharp
public static class SqlitePragmas
{
    public static void ApplyPerformancePragmas(SqliteConnection connection)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            PRAGMA journal_mode = WAL;
            PRAGMA synchronous = NORMAL;
            PRAGMA busy_timeout = 5000;
            PRAGMA cache_size = -20000;
            PRAGMA temp_store = MEMORY;
            PRAGMA mmap_io = 268435456;
            PRAGMA page_size = 4096;
            PRAGMA foreign_keys = ON;
        ";
        cmd.ExecuteNonQuery();
    }
}
```

### What Each Does

| PRAGMA | Value | Effect |
|--------|-------|--------|
| `journal_mode` | `WAL` | Concurrent reads during writes |
| `synchronous` | `NORMAL` | Safe with WAL; skips fsync on every commit (2-10x write speedup) |
| `busy_timeout` | `5000` | Wait up to 5s for locks instead of immediately returning SQLITE_BUSY |
| `cache_size` | `-20000` | 20MB page cache in memory (negative = KB). Default is ~2MB |
| `temp_store` | `MEMORY` | Temp tables and indices in RAM, not disk |
| `mmap_io` | `268435456` | Memory-map up to 256MB of the DB file. Bypasses read() syscalls |
| `page_size` | `4096` | Match filesystem block size. Only takes effect on new databases or after VACUUM |
| `foreign_keys` | `ON` | SQLite disables FK enforcement by default; enable if you use them |

### Per-Database Tuning

For the **SDE database** (`evedata.sqlite`), which is read-only, you can be more aggressive:

```sql
PRAGMA journal_mode = OFF;        -- No writes, no journal needed
PRAGMA synchronous = OFF;         -- No writes, no sync needed  
PRAGMA cache_size = -50000;       -- 50MB — this is your most-queried DB
PRAGMA mmap_io = 1073741824;      -- 1GB mmap — the entire SDE fits in memory
PRAGMA temp_store = MEMORY;
PRAGMA query_only = ON;           -- Enforce read-only at the SQLite level
```

For `esicache.db`, the defaults with WAL are sufficient. It's a simple key-value workload.

---

## 4. Indexing Your Hot Queries

Based on your repository methods, these are the queries that need attention.

### GetItemSummariesAsync(StructureId)

This aggregates all orders for a structure into one row per type. Ensure a covering index:

```sql
CREATE INDEX IF NOT EXISTS IX_MarketOrders_Structure_Type 
ON MarketOrders (StructureId, TypeId, IsBuyOrder) 
INCLUDE (Price, VolumeRemaining);
```

Note: SQLite doesn't support `INCLUDE` columns. Instead, create a covering index with all needed columns:

```sql
CREATE INDEX IF NOT EXISTS IX_MarketOrders_Summary 
ON MarketOrders (StructureId, TypeId, IsBuyOrder, Price, VolumeRemaining);
```

This lets SQLite answer the aggregation entirely from the index without touching the main table.

### GetOrdersForTypeAsync(StructureId, TypeId)

```sql
CREATE INDEX IF NOT EXISTS IX_MarketOrders_StructureType 
ON MarketOrders (StructureId, TypeId);
```

This is likely already covered by the summary index above (prefix match).

### CompareStructuresAsync(source, dest, ...)

This joins two structures' data. The summary index above should cover both sides. If the query filters on price ranges or volumes, ensure those columns are in the index.

### HasData(StructureId)

```sql
CREATE INDEX IF NOT EXISTS IX_MarketOrders_StructureId 
ON MarketOrders (StructureId);
```

Again, covered by the prefix of the summary index.

### How to Verify

Use `EXPLAIN QUERY PLAN` to confirm index usage:

```sql
EXPLAIN QUERY PLAN 
SELECT TypeId, MIN(Price), MAX(Price), SUM(VolumeRemaining)
FROM MarketOrders 
WHERE StructureId = ? AND IsBuyOrder = 0
GROUP BY TypeId;
```

Look for `SEARCH TABLE ... USING COVERING INDEX` — that's the ideal outcome.

---

## 5. Optimizing ReplaceAsync (Bulk Write)

`ReplaceAsync` replaces all market data for a structure. This is your heaviest write operation.

### Transaction Wrapping

Ensure the entire operation is a single transaction. Individual inserts outside a transaction each trigger a separate fsync.

```csharp
public async Task ReplaceAsync(StructureId structureId, IReadOnlyList<MarketOrder> orders)
{
    await Task.Run(() =>
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        SqlitePragmas.ApplyPerformancePragmas(connection);

        using var transaction = connection.BeginTransaction();
        
        // Delete existing
        using (var deleteCmd = connection.CreateCommand())
        {
            deleteCmd.Transaction = transaction;
            deleteCmd.CommandText = "DELETE FROM MarketOrders WHERE StructureId = @sid";
            deleteCmd.Parameters.AddWithValue("@sid", structureId.Value);
            deleteCmd.ExecuteNonQuery();
        }

        // Batch insert with prepared statement
        using (var insertCmd = connection.CreateCommand())
        {
            insertCmd.Transaction = transaction;
            insertCmd.CommandText = @"
                INSERT INTO MarketOrders 
                (OrderId, StructureId, TypeId, IsBuyOrder, Price, VolumeRemaining, 
                 VolumeTotal, MinVolume, Range, Duration, IssuedAt, SyncedAt)
                VALUES 
                (@oid, @sid, @tid, @buy, @price, @vr, @vt, @mv, @range, @dur, @issued, @synced)";
            
            var oid = insertCmd.Parameters.Add("@oid", SqliteType.Integer);
            var sid = insertCmd.Parameters.Add("@sid", SqliteType.Integer);
            var tid = insertCmd.Parameters.Add("@tid", SqliteType.Integer);
            var buy = insertCmd.Parameters.Add("@buy", SqliteType.Integer);
            var price = insertCmd.Parameters.Add("@price", SqliteType.Real);
            var vr = insertCmd.Parameters.Add("@vr", SqliteType.Integer);
            var vt = insertCmd.Parameters.Add("@vt", SqliteType.Integer);
            var mv = insertCmd.Parameters.Add("@mv", SqliteType.Integer);
            var range = insertCmd.Parameters.Add("@range", SqliteType.Text);
            var dur = insertCmd.Parameters.Add("@dur", SqliteType.Integer);
            var issued = insertCmd.Parameters.Add("@issued", SqliteType.Text);
            var synced = insertCmd.Parameters.Add("@synced", SqliteType.Text);
            
            insertCmd.Prepare(); // Compile the statement once
            
            foreach (var order in orders)
            {
                oid.Value = order.OrderId.Value;
                sid.Value = structureId.Value;
                tid.Value = order.TypeId.Value;
                buy.Value = order.IsBuyOrder ? 1 : 0;
                price.Value = order.Price;
                vr.Value = order.VolumeRemaining;
                vt.Value = order.VolumeTotal;
                mv.Value = order.MinVolume;
                range.Value = order.Range;
                dur.Value = order.Duration;
                issued.Value = order.IssuedAt.ToString();
                synced.Value = order.SyncedAt.ToString();
                
                insertCmd.ExecuteNonQuery();
            }
        }

        transaction.Commit();
    });
}
```

### Why This Is Fast

- **Single prepared statement** reused for every row (no per-row SQL parsing).
- **Parameter reuse** — same parameter objects, just update `.Value`. No allocation per row.
- **Single transaction** — one fsync at commit instead of one per insert.
- **`Task.Run`** — keeps the UI thread free (you're already doing this).

### Expected Performance

With WAL + single transaction + prepared statements, you should see 50,000-100,000+ inserts per second on modern hardware. A typical EVE structure has ~20,000-40,000 orders, so the insert phase should complete in under a second.

### Alternative: Raw SQL Batch Insert

If EF Core overhead is still too high, you can bypass it entirely for this operation and use raw `Microsoft.Data.Sqlite` as shown above. The key insight is that EF Core's change tracker adds overhead per entity that's unnecessary for bulk replace operations.

---

## 6. Task.Run Patterns — Getting Them Right

You're already using `Task.Run` to offload SQLite work. Here are refinements.

### Cancellation Support

Pass `CancellationToken` through to allow cancellation during long operations:

```csharp
public async Task<IReadOnlyList<MarketItemSummaryDto>> GetItemSummariesAsync(
    StructureId structureId, 
    CancellationToken ct = default)
{
    return await Task.Run(() =>
    {
        ct.ThrowIfCancellationRequested();
        
        using var connection = new SqliteConnection(_readConnectionString);
        connection.Open();
        // ... query execution
        
        var results = new List<MarketItemSummaryDto>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            ct.ThrowIfCancellationRequested(); // Check between rows
            results.Add(MapToDto(reader));
        }
        return results;
    }, ct);
}
```

### Don't Wrap Short Operations

Not everything needs `Task.Run`. Quick reads (like `HasData`) that complete in <1ms don't benefit from the thread pool hop overhead:

```csharp
// This is fine without Task.Run — it's a single indexed lookup
public bool HasData(StructureId structureId)
{
    using var connection = new SqliteConnection(_readConnectionString);
    connection.Open();
    using var cmd = connection.CreateCommand();
    cmd.CommandText = "SELECT EXISTS(SELECT 1 FROM MarketOrders WHERE StructureId = @sid)";
    cmd.Parameters.AddWithValue("@sid", structureId.Value);
    return (long)cmd.ExecuteScalar() == 1;
}
```

### ConfigureAwait(false) in Non-UI Code

In your services and repositories (not ViewModels), use `ConfigureAwait(false)` to avoid unnecessary marshaling back to the UI thread:

```csharp
// In StructureMarketRepository (non-UI code)
public async Task<IReadOnlyList<MarketItemSummaryDto>> GetItemSummariesAsync(StructureId sid)
{
    return await Task.Run(() => ExecuteSummaryQuery(sid)).ConfigureAwait(false);
}
```

---

## 7. SDE Query Optimization

The SDE database (`evedata.sqlite`) is read-only and queried heavily for type names, market groups, and blueprint data.

### Preload Hot Tables into Memory

At startup, load frequently-accessed SDE tables into dictionaries for O(1) lookup instead of repeated SQL queries:

```csharp
public class SdeCache
{
    private readonly Dictionary<TypeId, InvType> _types;
    private readonly Dictionary<int, MarketGroup> _marketGroups;
    
    public async Task InitializeAsync(EveOnlineDbContext sdeContext)
    {
        await Task.Run(() =>
        {
            _types = sdeContext.InvTypes
                .AsNoTracking()
                .ToDictionary(t => new TypeId(t.TypeId));
            
            _marketGroups = sdeContext.InvMarketGroups
                .AsNoTracking()
                .ToDictionary(g => g.MarketGroupId);
        });
    }
    
    public InvType? GetType(TypeId id) => _types.GetValueOrDefault(id);
    public MarketGroup? GetMarketGroup(int id) => _marketGroups.GetValueOrDefault(id);
}
```

### Why This Works for EPIC

- `InvTypes` has ~47,000 rows. At ~200 bytes each, that's ~9MB in memory — trivial.
- `InvMarketGroups` has ~2,500 rows — negligible.
- Eliminates thousands of individual SDE queries during tree building and market display.
- `AsNoTracking()` avoids EF Core change tracker overhead.

### TreeView Building

`MarketCategoryNode.BuildTree` and `BuildFilteredTree` likely join market orders with SDE type/group data. If you preload the SDE data, tree building becomes pure in-memory operations — no SQL at all for the SDE side.

---

## 8. EF Core Specific Optimizations

### Disable Change Tracking for Read Queries

For all read operations, use `AsNoTracking()`:

```csharp
var orders = await context.MarketOrders
    .AsNoTracking()
    .Where(o => o.StructureId == structureId)
    .ToListAsync();
```

Or set it as the default for read contexts:

```csharp
// In your read-only context configuration
context.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
context.ChangeTracker.AutoDetectChangesEnabled = false;
```

### Use Raw SQL for Complex Aggregations

Your `GetItemSummariesAsync` and `CompareStructuresAsync` are already raw SQL (based on the CLAUDE.md descriptions). Keep it that way — EF Core's LINQ translation adds overhead and sometimes generates suboptimal SQL for complex aggregations.

### Compiled Queries for Hot Paths

For queries executed repeatedly with different parameters:

```csharp
private static readonly Func<LocalDbContext, long, IAsyncEnumerable<OrderDetailDto>> 
    _getOrdersQuery = EF.CompileAsyncQuery(
        (LocalDbContext ctx, long typeId) =>
            ctx.MarketOrders
                .AsNoTracking()
                .Where(o => o.TypeId == typeId)
                .Select(o => new OrderDetailDto { /* ... */ }));
```

Note: Compiled queries skip the expression tree evaluation on each call. The benefit is small for raw SQL queries but meaningful for LINQ-based queries.

---

## 9. Monitoring and Diagnostics

### SQLite Compile Options Check

Verify your SQLite build supports the features above:

```sql
PRAGMA compile_options;
```

Look for `ENABLE_FTS5`, `THREADSAFE=1`, and `ENABLE_WAL` (WAL is enabled by default in all modern builds).

### Query Timing

Add simple timing to your repository methods during development:

```csharp
public async Task<IReadOnlyList<MarketItemSummaryDto>> GetItemSummariesAsync(StructureId sid)
{
    var sw = Stopwatch.StartNew();
    var result = await Task.Run(() => ExecuteSummaryQuery(sid));
    sw.Stop();
    Log.Debug("GetItemSummaries for {StructureId}: {ElapsedMs}ms, {Count} rows", 
        sid, sw.ElapsedMilliseconds, result.Count);
    return result;
}
```

### EXPLAIN QUERY PLAN

Run this against your actual queries to verify index usage. Do this once during development, not at runtime:

```sql
EXPLAIN QUERY PLAN <your query here>;
```

The output tells you whether SQLite is using your indexes (`SEARCH ... USING INDEX`) or scanning the full table (`SCAN TABLE`).

---

## Implementation Priority

| Priority | Change | Effort | Impact |
|----------|--------|--------|--------|
| 1 | Enable WAL mode + synchronous=NORMAL | 10 min | High — unblocks concurrent reads during sync |
| 2 | Apply PRAGMA tuning (cache_size, mmap, temp_store, busy_timeout) | 10 min | Medium — faster reads across the board |
| 3 | SDE aggressive PRAGMAs (journal_mode=OFF, mmap full file) | 10 min | Medium — SDE queries become near-instant |
| 4 | Separate read/write connections for localdata.db | 1-2 hrs | High — eliminates read/write contention |
| 5 | Preload SDE hot tables into memory | 1-2 hrs | High — eliminates SDE SQL during tree building |
| 6 | Optimize ReplaceAsync with prepared statements | 1-2 hrs | High — bulk sync completes in <1s |
| 7 | Add covering indexes for hot queries | 30 min | Medium — depends on current index state |
| 8 | EF Core NoTracking defaults for read contexts | 30 min | Low-Medium — reduces GC pressure |
| 9 | Compiled EF queries for LINQ-based hot paths | 1 hr | Low — marginal for raw SQL queries |

Items 1-3 can be done in under 30 minutes and will likely resolve most of your performance issues. Items 4-6 are the next tier if you still see problems after the PRAGMA changes.
