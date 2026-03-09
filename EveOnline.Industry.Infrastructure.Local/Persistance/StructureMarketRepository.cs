using EveOnline.Core.Ids;
using EveOnline.Industry.Domain.Aggregates.Market;
using Microsoft.EntityFrameworkCore;

namespace EveOnline.Industry.Infrastructure.Local.Persistance;

public class StructureMarketRepository
{
    private readonly LocalDbContext _dbContext;

    public StructureMarketRepository(LocalDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<StructureMarket?> GetByStructureId(StructureId structureId)
    {
        return await _dbContext.StructureMarkets
            .Include(m => m.Items)
            .ThenInclude(i => i.Orders)
            .SingleOrDefaultAsync(m => m.Id == structureId);
    }

    public async Task<List<StructureMarket>> GetAll()
    {
        return await _dbContext.StructureMarkets
            .Include(m => m.Items)
            .ThenInclude(i => i.Orders)
            .ToListAsync();
    }

    public async Task<bool> HasData(StructureId structureId)
    {
        return await _dbContext.StructureMarkets
            .AnyAsync(m => m.Id == structureId);
    }

    public async Task ReplaceAsync(StructureMarket market)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync();

        // Fast cascade delete via raw SQL — avoids loading the full entity graph
        await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"DELETE FROM structure_markets WHERE id = {market.Id.Value}");

        // Bulk insert with change detection disabled for performance
        var previousAutoDetect = _dbContext.ChangeTracker.AutoDetectChangesEnabled;
        _dbContext.ChangeTracker.AutoDetectChangesEnabled = false;
        try
        {
            _dbContext.StructureMarkets.Add(market);
            await _dbContext.SaveChangesAsync();
        }
        finally
        {
            _dbContext.ChangeTracker.AutoDetectChangesEnabled = previousAutoDetect;
            // Detach all tracked entities to free memory and avoid stale state
            _dbContext.ChangeTracker.Clear();
        }

        await transaction.CommitAsync();
    }
}
