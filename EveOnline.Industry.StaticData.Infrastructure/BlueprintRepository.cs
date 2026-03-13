using Dapper;
using EveOnline.Core.Ids;
using EveOnline.Industry.Domain.Aggregates;
using EveOnline.Industry.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace EveOnline.Industry.StaticData.Infrastructure;

/// <summary>
/// SDE-backed implementation of IBlueprintRepository.
/// Uses Dapper for efficient querying of the read-only SDE database.
/// </summary>
public class BlueprintRepository : IBlueprintRepository
{
    private readonly EveOnlineDbContext _db;

    public BlueprintRepository(EveOnlineDbContext db)
    {
        _db = db;
    }

    public async Task<Blueprint?> GetBlueprintByTypeIdAsync(int blueprintTypeId)
    {
        var connection = _db.Database.GetDbConnection();

        // Check blueprint exists
        var bp = await connection.QueryFirstOrDefaultAsync<dynamic>(
            "SELECT typeID, maxProductionLimit FROM industryBlueprints WHERE typeID = @TypeId",
            new { TypeId = blueprintTypeId });

        if (bp is null) return null;

        return await BuildBlueprintAggregate(connection, blueprintTypeId, (int?)bp.maxProductionLimit);
    }

    public async Task<Blueprint?> GetBlueprintByProductTypeIdAsync(int productTypeId)
    {
        var connection = _db.Database.GetDbConnection();

        // Find blueprint that manufactures this product (activityID = 1 for manufacturing)
        var bpTypeId = await connection.QueryFirstOrDefaultAsync<int?>(
            @"SELECT iap.typeID
              FROM industryActivityProducts iap
              WHERE iap.productTypeID = @ProductTypeId AND iap.activityID = 1
              LIMIT 1",
            new { ProductTypeId = productTypeId });

        if (bpTypeId is null) return null;

        return await GetBlueprintByTypeIdAsync(bpTypeId.Value);
    }

    public async Task<List<BlueprintSummary>> GetAllBlueprintSummariesAsync()
    {
        var connection = _db.Database.GetDbConnection();

        // Load all market groups for full hierarchy traversal
        var marketGroups = await connection.QueryAsync<MarketGroupRow>(
            "SELECT marketGroupID, parentGroupID, marketGroupName FROM invMarketGroups");
        var mgLookup = marketGroups.ToDictionary(g => g.MarketGroupID);
        var pathCache = new Dictionary<int, string[]>();

        // Query blueprints with product info.
        // Use the BLUEPRINT's own market group for category hierarchy (under "Blueprints & Reactions"),
        // falling back to the PRODUCT's market group for blueprints without one (~2200 items).
        var rows = await connection.QueryAsync<BlueprintSummaryRow>(
            @"SELECT
                ib.typeID AS BlueprintTypeId,
                bpType.typeName AS BlueprintName,
                bpType.marketGroupID AS BlueprintMarketGroupId,
                iap.productTypeID AS ProductTypeId,
                prodType.typeName AS ProductName,
                prodType.marketGroupID AS ProductMarketGroupId,
                cat.categoryName AS CategoryName,
                grp.groupName AS GroupName
              FROM industryBlueprints ib
              INNER JOIN invTypes bpType ON bpType.typeID = ib.typeID
              LEFT JOIN industryActivityProducts iap ON iap.typeID = ib.typeID AND iap.activityID = 1
              LEFT JOIN invTypes prodType ON prodType.typeID = iap.productTypeID
              LEFT JOIN invGroups grp ON grp.groupID = prodType.groupID
              LEFT JOIN invCategories cat ON cat.categoryID = grp.categoryID
              WHERE bpType.published = 1");

        return rows.Select(r =>
        {
            // Build full category path by walking the market group hierarchy.
            // Prefer the blueprint's own market group (under "Blueprints & Reactions" tree),
            // which strips the root to give: Ships > Battlecruisers > ...
            // For ~2200 blueprints without a market group, fall back to the product's
            // market group (under the product tree: Ships > Battlecruisers > ...),
            // keeping the root since it IS the category name.
            string[] segments;
            if (r.BlueprintMarketGroupId.HasValue)
            {
                segments = GetMarketGroupPath(r.BlueprintMarketGroupId.Value, mgLookup, pathCache, stripRoot: true);
            }
            else if (r.ProductMarketGroupId.HasValue)
            {
                // Product market group root IS the category (e.g. "Ships"), so don't strip it
                segments = GetMarketGroupPath(r.ProductMarketGroupId.Value, mgLookup, pathCache, stripRoot: false);
            }
            else
            {
                // Last resort fallback to category/group
                var fallback = new List<string>();
                if (!string.IsNullOrEmpty(r.CategoryName))
                    fallback.Add(r.CategoryName);
                if (!string.IsNullOrEmpty(r.GroupName))
                    fallback.Add(r.GroupName);
                segments = fallback.ToArray();
            }

            var categoryPath = string.Join(" | ", segments);

            return new BlueprintSummary(
                BlueprintTypeId: r.BlueprintTypeId,
                BlueprintName: r.BlueprintName ?? $"Blueprint #{r.BlueprintTypeId}",
                ProductTypeId: r.ProductTypeId,
                ProductName: r.ProductName,
                CategoryPath: categoryPath,
                CategorySegments: segments,
                HasManufacturing: r.ProductTypeId is not null,
                HasInvention: false,
                HasReaction: false);
        }).ToList();
    }

    /// <summary>
    /// Walks the market group parent chain to build the full path.
    /// When <paramref name="stripRoot"/> is true, removes the top-level root
    /// (e.g. "Blueprints &amp; Reactions") since it's not useful for blueprint tree display.
    /// When false, keeps the full path (used for product market groups where the root IS meaningful).
    /// </summary>
    private static string[] GetMarketGroupPath(
        int marketGroupId,
        Dictionary<int, MarketGroupRow> lookup,
        Dictionary<int, string[]> cache,
        bool stripRoot)
    {
        // Cache key includes strip mode to avoid conflicts
        var cacheKey = stripRoot ? marketGroupId : -marketGroupId;
        if (cache.TryGetValue(cacheKey, out var cached))
            return cached;

        var parts = new List<string>();
        var currentId = (int?)marketGroupId;
        while (currentId.HasValue && lookup.TryGetValue(currentId.Value, out var mg))
        {
            parts.Add(mg.MarketGroupName ?? "Unknown");
            currentId = mg.ParentGroupID;
        }

        parts.Reverse();

        // Strip the top-level root node (e.g. "Blueprints & Reactions") if requested and path is deep enough
        if (stripRoot && parts.Count > 1)
            parts.RemoveAt(0);

        var segments = parts.ToArray();
        cache[cacheKey] = segments;
        return segments;
    }

    public async Task<string?> GetTypeNameAsync(int typeId)
    {
        var connection = _db.Database.GetDbConnection();
        return await connection.QueryFirstOrDefaultAsync<string?>(
            "SELECT typeName FROM invTypes WHERE typeID = @TypeId",
            new { TypeId = typeId });
    }

    public async Task<bool> IsBuildableAsync(int typeId)
    {
        var connection = _db.Database.GetDbConnection();
        var count = await connection.QueryFirstOrDefaultAsync<int>(
            @"SELECT COUNT(*) FROM industryActivityProducts iap
              WHERE iap.productTypeID = @TypeId AND iap.activityID = 1",
            new { TypeId = typeId });
        return count > 0;
    }

    public async Task<int?> GetMetaGroupIdAsync(int typeId)
    {
        var connection = _db.Database.GetDbConnection();
        return await connection.QueryFirstOrDefaultAsync<int?>(
            "SELECT metaGroupID FROM invMetaTypes WHERE typeID = @TypeId",
            new { TypeId = typeId });
    }

    private async Task<Blueprint> BuildBlueprintAggregate(
        System.Data.Common.DbConnection connection,
        int blueprintTypeId,
        int? maxProductionLimit)
    {
        var blueprint = new Blueprint(new TypeId(blueprintTypeId), maxProductionLimit);

        // Load activities
        var activities = await connection.QueryAsync<dynamic>(
            "SELECT typeID, activityID, time FROM industryActivity WHERE typeID = @TypeId",
            new { TypeId = blueprintTypeId });

        foreach (var act in activities)
        {
            int activityId = (int)act.activityID;
            int? time = (int?)act.time;
            var activity = blueprint.AddActivity(
                new ActivityId(activityId),
                time.HasValue ? TimeSpan.FromSeconds(time.Value) : null);

            // Initialize collections
            activity.Products = new List<BlueprintTypeEntity>();
            activity.RequiredMaterials = new List<BlueprintTypeEntity>();
            activity.RequiredSkills = new List<SkillRequirement>();

            // Load materials
            var materials = await connection.QueryAsync<dynamic>(
                @"SELECT materialTypeID, quantity
                  FROM industryActivityMaterials
                  WHERE typeID = @TypeId AND activityID = @ActivityId",
                new { TypeId = blueprintTypeId, ActivityId = activityId });

            foreach (var mat in materials)
            {
                activity.AddMaterialRequirement(new TypeId((int)mat.materialTypeID), (int?)mat.quantity);
            }

            // Load products
            var products = await connection.QueryAsync<dynamic>(
                @"SELECT productTypeID, quantity
                  FROM industryActivityProducts
                  WHERE typeID = @TypeId AND activityID = @ActivityId",
                new { TypeId = blueprintTypeId, ActivityId = activityId });

            foreach (var prod in products)
            {
                activity.AddProduct(new TypeId((int)prod.productTypeID), (int?)prod.quantity);
            }

            // Load skills
            var skills = await connection.QueryAsync<dynamic>(
                @"SELECT skillID, level
                  FROM industryActivitySkills
                  WHERE typeID = @TypeId AND activityID = @ActivityId",
                new { TypeId = blueprintTypeId, ActivityId = activityId });

            foreach (var skill in skills)
            {
                activity.AddSkillRequirement(new TypeId((int)skill.skillID), (int)skill.level);
            }

            // Load probability
            var probability = await connection.QueryFirstOrDefaultAsync<decimal?>(
                @"SELECT probability
                  FROM industryActivityProbabilities
                  WHERE typeID = @TypeId AND activityID = @ActivityId
                  LIMIT 1",
                new { TypeId = blueprintTypeId, ActivityId = activityId });

            if (probability.HasValue)
            {
                activity.SetSuccessProbability((float)probability.Value);
            }
        }

        return blueprint;
    }

    private class BlueprintSummaryRow
    {
        public int BlueprintTypeId { get; set; }
        public string? BlueprintName { get; set; }
        public int? ProductTypeId { get; set; }
        public string? ProductName { get; set; }
        public int? BlueprintMarketGroupId { get; set; }
        public int? ProductMarketGroupId { get; set; }
        public string? CategoryName { get; set; }
        public string? GroupName { get; set; }
    }

    private class MarketGroupRow
    {
        public int MarketGroupID { get; set; }
        public int? ParentGroupID { get; set; }
        public string? MarketGroupName { get; set; }
    }
}
