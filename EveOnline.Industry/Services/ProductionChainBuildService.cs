using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using EveOnline.Core.Ids;
using EveOnline.Industry.Domain.Aggregates;
using EveOnline.Industry.Domain.Repositories;
using EveOnline.Industry.Domain.Services;
using EveOnline.Industry.Domain.ValueObjects;

namespace EveOnline.Industry.Services;

/// <summary>
/// Orchestrates production chain calculations: recursive BOM expansion,
/// T2 detection, cost rollup, and shopping list aggregation.
/// </summary>
public class ProductionChainBuildService
{
    private readonly IBlueprintRepository _blueprintRepo;

    public ProductionChainBuildService(IBlueprintRepository blueprintRepo)
    {
        _blueprintRepo = blueprintRepo;
    }

    /// <summary>
    /// Builds a complete production chain for a product.
    /// </summary>
    /// <param name="productTypeId">The product to build</param>
    /// <param name="quantity">How many of the product to manufacture</param>
    /// <param name="meLevel">Material Efficiency level (0-10)</param>
    /// <param name="teLevel">Time Efficiency level (0-20)</param>
    /// <param name="facility">Facility profile for bonuses</param>
    /// <param name="rig">Rig bonus for the facility</param>
    /// <param name="security">Security level for rig scaling</param>
    /// <param name="priceProvider">Function returning best sell price for a type. Null if unknown.</param>
    /// <param name="volumeProvider">Function returning packaged volume (m³) for a type.</param>
    /// <param name="makeOrBuyDecisions">Per-type make vs buy overrides. Missing = Buy.</param>
    /// <param name="systemCostIndex">System cost index for job cost. Default 0.</param>
    public async Task<ProductionChain?> CalculateChainAsync(
        int productTypeId,
        int quantity,
        int meLevel,
        int teLevel,
        FacilityProfile facility,
        RigBonus rig,
        SecurityLevel security,
        Func<int, double?> priceProvider,
        Func<int, double> volumeProvider,
        Dictionary<int, MakeOrBuy>? makeOrBuyDecisions = null,
        double systemCostIndex = 0.0)
    {
        // Find the blueprint that produces this product
        var blueprint = await _blueprintRepo.GetBlueprintByProductTypeIdAsync(productTypeId);
        if (blueprint is null) return null;

        var mfgActivity = blueprint.BlueprintActivities
            .FirstOrDefault(a => a.Id == new ActivityId(1));
        if (mfgActivity is null) return null;

        var product = mfgActivity.Products?.FirstOrDefault();
        var outputPerRun = product?.Quantity ?? 1;
        var runs = (int)Math.Ceiling((double)quantity / outputPerRun);

        var productName = await _blueprintRepo.GetTypeNameAsync(productTypeId) ?? "Unknown";
        var decisions = makeOrBuyDecisions ?? new Dictionary<int, MakeOrBuy>();
        var facilityMe = facility.MeMultiplier;
        var rigMe = rig.GetMaterialMultiplier(security);
        var facilityTime = facility.TimeMultiplier;
        var rigTime = rig.GetTimeMultiplier(security);

        // Calculate build time for the root product
        var baseTime = mfgActivity.CompletionTime ?? TimeSpan.Zero;
        var buildTime = IndustryCalculationService.CalculateJobTime(
            baseTime, runs, teLevel, facilityTime, rigTime);

        // Build the chain tree recursively
        var children = await BuildChainChildrenAsync(
            mfgActivity, runs, meLevel, teLevel, facilityMe, rigMe, facilityTime, rigTime,
            priceProvider, decisions, depth: 1, systemCostIndex);

        // Calculate job installation cost
        var productPrice = priceProvider(productTypeId) ?? 0;
        var jobCost = IndustryCalculationService.CalculateJobCost(
            productPrice, systemCostIndex, runs, facility.TaxMultiplier);

        // Calculate material cost from children
        var materialCost = SumBuyCosts(children);
        var totalBuildCost = materialCost + jobCost;

        // Total buy cost = just buying the product from market
        var totalBuyCost = (priceProvider(productTypeId) ?? 0) * quantity;

        var rootNode = new ProductionChainNode
        {
            TypeId = productTypeId,
            TypeName = productName,
            IconUrl = $"https://images.evetech.net/types/{productTypeId}/icon?size=32",
            ActivityType = ChainActivityType.Manufacture,
            Quantity = quantity,
            Runs = runs,
            MeLevel = meLevel,
            UnitCost = runs > 0 ? totalBuildCost / quantity : 0,
            TotalCost = totalBuildCost,
            BuildTime = buildTime,
            MakeOrBuy = MakeOrBuy.Make,
            Depth = 0,
            Children = children
        };

        var flatNodes = ProductionChain.FlattenChain(rootNode);
        var shoppingList = ProductionChain.AggregateShoppingList(rootNode, volumeProvider);
        var criticalPath = ProductionChain.CalculateCriticalPath(rootNode);

        return new ProductionChain
        {
            ProductTypeId = productTypeId,
            ProductName = productName,
            Quantity = quantity,
            RootNode = rootNode,
            FlatNodes = flatNodes,
            ShoppingList = shoppingList,
            TotalBuildCost = totalBuildCost,
            TotalBuyCost = totalBuyCost,
            TotalBuildTime = criticalPath
        };
    }

    private async Task<List<ProductionChainNode>> BuildChainChildrenAsync(
        BlueprintActivity activity,
        int runs,
        int meLevel,
        int teLevel,
        double facilityMe,
        double rigMe,
        double facilityTime,
        double rigTime,
        Func<int, double?> priceProvider,
        Dictionary<int, MakeOrBuy> decisions,
        int depth,
        double systemCostIndex,
        int maxDepth = 10)
    {
        var nodes = new List<ProductionChainNode>();
        if (activity.RequiredMaterials is null || depth > maxDepth) return nodes;

        foreach (var material in activity.RequiredMaterials)
        {
            var typeId = (int)material.Id.Value;
            var baseQty = material.Quantity ?? 0;
            var typeName = await _blueprintRepo.GetTypeNameAsync(typeId) ?? $"Type #{typeId}";
            var isBuildable = await _blueprintRepo.IsBuildableAsync(typeId);

            var adjustedQty = IndustryCalculationService.CalculateAdjustedMaterials(
                baseQty, runs, meLevel, facilityMe, rigMe);

            var unitPrice = priceProvider(typeId) ?? 0;
            var makeOrBuy = decisions.TryGetValue(typeId, out var decision) ? decision : MakeOrBuy.Buy;
            var children = new List<ProductionChainNode>();
            double totalCost;
            var buildTime = TimeSpan.Zero;
            var activityType = ChainActivityType.Buy;
            var nodeRuns = 0;

            if (makeOrBuy == MakeOrBuy.Make && isBuildable)
            {
                var subBlueprint = await _blueprintRepo.GetBlueprintByProductTypeIdAsync(typeId);
                if (subBlueprint is not null)
                {
                    var subMfg = subBlueprint.BlueprintActivities
                        .FirstOrDefault(a => a.Id == new ActivityId(1));

                    // Check if this is a reaction (activity 11)
                    var subReaction = subBlueprint.BlueprintActivities
                        .FirstOrDefault(a => a.Id == new ActivityId(11));

                    if (subMfg is not null)
                    {
                        activityType = ChainActivityType.Manufacture;
                        var subProduct = subMfg.Products?.FirstOrDefault();
                        var outputPerRun = subProduct?.Quantity ?? 1;
                        nodeRuns = (int)Math.Ceiling((double)adjustedQty / outputPerRun);

                        var subBaseTime = subMfg.CompletionTime ?? TimeSpan.Zero;
                        buildTime = IndustryCalculationService.CalculateJobTime(
                            subBaseTime, nodeRuns, teLevel, facilityTime, rigTime);

                        children = await BuildChainChildrenAsync(
                            subMfg, nodeRuns, meLevel, teLevel, facilityMe, rigMe,
                            facilityTime, rigTime, priceProvider, decisions, depth + 1,
                            systemCostIndex, maxDepth);

                        totalCost = SumBuyCosts(children);
                    }
                    else if (subReaction is not null)
                    {
                        // Reactions are buy leaves in v1
                        activityType = ChainActivityType.Buy;
                        makeOrBuy = MakeOrBuy.Buy;
                        totalCost = unitPrice * adjustedQty;
                    }
                    else
                    {
                        totalCost = unitPrice * adjustedQty;
                    }
                }
                else
                {
                    totalCost = unitPrice * adjustedQty;
                }
            }
            else
            {
                totalCost = unitPrice * adjustedQty;
            }

            nodes.Add(new ProductionChainNode
            {
                TypeId = typeId,
                TypeName = typeName,
                IconUrl = $"https://images.evetech.net/types/{typeId}/icon?size=32",
                ActivityType = activityType,
                Quantity = adjustedQty,
                Runs = nodeRuns,
                MeLevel = makeOrBuy == MakeOrBuy.Make ? meLevel : 0,
                UnitCost = adjustedQty > 0 ? totalCost / adjustedQty : unitPrice,
                TotalCost = totalCost,
                BuildTime = buildTime,
                MakeOrBuy = makeOrBuy,
                Depth = depth,
                Children = children
            });
        }

        return nodes;
    }

    private static double SumBuyCosts(List<ProductionChainNode> nodes)
    {
        double total = 0;
        foreach (var node in nodes)
        {
            if (node.Children.Count > 0)
                total += SumBuyCosts(node.Children);
            else
                total += node.TotalCost;
        }
        return total;
    }
}
