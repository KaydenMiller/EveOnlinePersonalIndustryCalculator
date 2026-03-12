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

        // Query all published blueprints with their manufacturing product and category path
        var rows = await connection.QueryAsync<BlueprintSummaryRow>(
            @"SELECT
                ib.typeID AS BlueprintTypeId,
                bpType.typeName AS BlueprintName,
                iap.productTypeID AS ProductTypeId,
                prodType.typeName AS ProductName,
                cat.categoryName AS CategoryName,
                grp.groupName AS GroupName,
                mg.marketGroupName AS MarketGroupName,
                pmg.marketGroupName AS ParentMarketGroupName,
                pmg2.marketGroupName AS GrandparentMarketGroupName
              FROM industryBlueprints ib
              INNER JOIN invTypes bpType ON bpType.typeID = ib.typeID
              LEFT JOIN industryActivityProducts iap ON iap.typeID = ib.typeID AND iap.activityID = 1
              LEFT JOIN invTypes prodType ON prodType.typeID = iap.productTypeID
              LEFT JOIN invGroups grp ON grp.groupID = prodType.groupID
              LEFT JOIN invCategories cat ON cat.categoryID = grp.categoryID
              LEFT JOIN invMarketGroups mg ON mg.marketGroupID = prodType.marketGroupID
              LEFT JOIN invMarketGroups pmg ON pmg.marketGroupID = mg.parentGroupID
              LEFT JOIN invMarketGroups pmg2 ON pmg2.marketGroupID = pmg.parentGroupID
              WHERE bpType.published = 1");

        return rows.Select(r =>
        {
            // Build category path from market group hierarchy
            var segments = new List<string>();
            if (!string.IsNullOrEmpty(r.GrandparentMarketGroupName))
                segments.Add(r.GrandparentMarketGroupName);
            if (!string.IsNullOrEmpty(r.ParentMarketGroupName))
                segments.Add(r.ParentMarketGroupName);
            if (!string.IsNullOrEmpty(r.MarketGroupName))
                segments.Add(r.MarketGroupName);

            // Fallback to category/group if no market group
            if (segments.Count == 0)
            {
                if (!string.IsNullOrEmpty(r.CategoryName))
                    segments.Add(r.CategoryName);
                if (!string.IsNullOrEmpty(r.GroupName))
                    segments.Add(r.GroupName);
            }

            var categoryPath = string.Join(" | ", segments);

            return new BlueprintSummary(
                BlueprintTypeId: r.BlueprintTypeId,
                BlueprintName: r.BlueprintName ?? $"Blueprint #{r.BlueprintTypeId}",
                ProductTypeId: r.ProductTypeId,
                ProductName: r.ProductName,
                CategoryPath: categoryPath,
                CategorySegments: segments.ToArray(),
                HasManufacturing: r.ProductTypeId is not null,
                HasInvention: false, // populated below if needed
                HasReaction: false);
        }).ToList();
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
            "SELECT typeID, activityID, time FROM industryActivities WHERE typeID = @TypeId",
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
        public string? CategoryName { get; set; }
        public string? GroupName { get; set; }
        public string? MarketGroupName { get; set; }
        public string? ParentMarketGroupName { get; set; }
        public string? GrandparentMarketGroupName { get; set; }
    }
}
