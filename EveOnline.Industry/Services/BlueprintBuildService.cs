using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using EveOnline.Core.Ids;
using EveOnline.Industry.Domain.Aggregates;
using EveOnline.Industry.Domain.Repositories;
using EveOnline.Industry.Domain.Services;
using EveOnline.Industry.Domain.ValueObjects;
using EveOnline.Industry.Observability;

namespace EveOnline.Industry.Services;

/// <summary>
/// Orchestrates blueprint build calculations: loads blueprint from SDE,
/// applies ME/TE + facility bonuses, looks up market prices, and builds
/// a complete BlueprintBuildResult with cost rollup and BOM tree.
/// </summary>
public class BlueprintBuildService
{
    private readonly IBlueprintRepository _blueprintRepo;

    public BlueprintBuildService(IBlueprintRepository blueprintRepo)
    {
        _blueprintRepo = blueprintRepo;
    }

    /// <summary>
    /// Calculates a full build result for a blueprint.
    /// </summary>
    /// <param name="blueprintTypeId">The blueprint's type ID in the SDE</param>
    /// <param name="runs">Number of manufacturing runs</param>
    /// <param name="meLevel">Material Efficiency level (0-10)</param>
    /// <param name="teLevel">Time Efficiency level (0-20)</param>
    /// <param name="facility">Facility profile (NPC Station, Raitaru, etc.)</param>
    /// <param name="rig">Rig bonus profile</param>
    /// <param name="security">Security level for rig bonus scaling</param>
    /// <param name="priceProvider">Function to look up best sell price for a type ID. Returns null if unknown.</param>
    /// <param name="makeOrBuyDecisions">Per-type overrides for make vs. buy. If absent, defaults to Buy.</param>
    /// <param name="systemCostIndex">System cost index for job cost calculation. Default 0.</param>
    public async Task<BlueprintBuildResult?> CalculateAsync(
        int blueprintTypeId,
        int runs,
        int meLevel,
        int teLevel,
        FacilityProfile facility,
        RigBonus rig,
        SecurityLevel security,
        Func<int, double?> priceProvider,
        Dictionary<int, MakeOrBuy>? makeOrBuyDecisions = null,
        double systemCostIndex = 0.0,
        Dictionary<int, long>? materialOnHand = null)
    {
        using var span = AppObservability.Tracer.StartActivity("blueprint.calculate_build", ActivityKind.Internal);
        span?.SetTag("blueprint.type_id", blueprintTypeId);
        span?.SetTag("runs", runs);

        var blueprint = await _blueprintRepo.GetBlueprintByTypeIdAsync(blueprintTypeId);
        if (blueprint is null) return null;

        // Find the manufacturing activity (activityId = 1)
        var mfgActivity = blueprint.BlueprintActivities
            .FirstOrDefault(a => a.Id == new ActivityId(1));
        if (mfgActivity is null) return null;

        // Get product info
        var product = mfgActivity.Products?.FirstOrDefault();
        var productTypeId = product is not null ? (int)product.Id.Value : 0;
        var productName = productTypeId > 0
            ? await _blueprintRepo.GetTypeNameAsync(productTypeId) ?? "Unknown"
            : "Unknown";
        var blueprintName = await _blueprintRepo.GetTypeNameAsync(blueprintTypeId) ?? "Unknown Blueprint";

        // Calculate facility and rig multipliers
        var facilityMe = facility.MeMultiplier;
        var rigMe = rig.GetMaterialMultiplier(security);
        var facilityTime = facility.TimeMultiplier;
        var rigTime = rig.GetTimeMultiplier(security);

        // Build the BOM tree
        var decisions = makeOrBuyDecisions ?? new Dictionary<int, MakeOrBuy>();
        var bomTree = await BuildBomTreeAsync(
            mfgActivity, runs, meLevel, facilityMe, rigMe, priceProvider, decisions, depth: 0, materialOnHand);

        // Flatten BOM for DataGrid display
        var flatBom = BlueprintBuildResult.FlattenBom(bomTree);

        // Calculate total material cost (sum of all leaf-level buy costs)
        var materialCost = CalculateTotalMaterialCost(bomTree);

        // Calculate job time
        var baseTime = mfgActivity.CompletionTime ?? TimeSpan.Zero;
        var buildTime = IndustryCalculationService.CalculateJobTime(
            baseTime, runs, teLevel, facilityTime, rigTime);

        // Calculate job cost (installation fee)
        // Use the product's estimated value from market price as a rough estimate
        var productPrice = priceProvider(productTypeId) ?? 0;
        var jobCost = IndustryCalculationService.CalculateJobCost(
            productPrice, systemCostIndex, runs, facility.TaxMultiplier);

        // Get sell price for profit calculation
        var sellPrice = priceProvider(productTypeId);

        return new BlueprintBuildResult
        {
            BlueprintTypeId = blueprintTypeId,
            BlueprintName = blueprintName,
            ProductTypeId = productTypeId,
            ProductName = productName,
            Runs = runs,
            MeLevel = meLevel,
            TeLevel = teLevel,
            Facility = facility,
            BomTree = bomTree,
            FlatBom = flatBom,
            MaterialCost = materialCost,
            JobCost = jobCost,
            SellPrice = sellPrice,
            BuildTime = buildTime
        };
    }

    private async Task<List<BomLine>> BuildBomTreeAsync(
        BlueprintActivity activity,
        int runs,
        int meLevel,
        double facilityMe,
        double rigMe,
        Func<int, double?> priceProvider,
        Dictionary<int, MakeOrBuy> decisions,
        int depth,
        Dictionary<int, long>? materialOnHand = null)
    {
        var lines = new List<BomLine>();
        if (activity.RequiredMaterials is null) return lines;

        foreach (var material in activity.RequiredMaterials)
        {
            var typeId = (int)material.Id.Value;
            var baseQty = material.Quantity ?? 0;
            var typeName = await _blueprintRepo.GetTypeNameAsync(typeId) ?? $"Type #{typeId}";
            var isBuildable = await _blueprintRepo.IsBuildableAsync(typeId);

            var adjustedQty = IndustryCalculationService.CalculateAdjustedMaterials(
                baseQty, runs, meLevel, facilityMe, rigMe);

            var unitPrice = priceProvider(typeId);
            var makeOrBuy = decisions.TryGetValue(typeId, out var decision) ? decision : MakeOrBuy.Buy;
            var children = new List<BomLine>();

            double totalCost;

            if (makeOrBuy == MakeOrBuy.Make && isBuildable)
            {
                // Recursively expand sub-blueprint
                var subBlueprint = await _blueprintRepo.GetBlueprintByProductTypeIdAsync(typeId);
                if (subBlueprint is not null)
                {
                    var subMfg = subBlueprint.BlueprintActivities
                        .FirstOrDefault(a => a.Id == new ActivityId(1));
                    if (subMfg is not null)
                    {
                        // For sub-components, runs = adjustedQty (we need adjustedQty of this material)
                        var subProduct = subMfg.Products?.FirstOrDefault();
                        var outputPerRun = subProduct?.Quantity ?? 1;
                        var subRuns = (int)Math.Ceiling((double)adjustedQty / outputPerRun);

                        children = await BuildBomTreeAsync(
                            subMfg, subRuns, meLevel, facilityMe, rigMe,
                            priceProvider, decisions, depth + 1, materialOnHand);

                        totalCost = CalculateTotalMaterialCost(children);
                    }
                    else
                    {
                        totalCost = unitPrice.HasValue ? unitPrice.Value * adjustedQty : 0;
                    }
                }
                else
                {
                    totalCost = unitPrice.HasValue ? unitPrice.Value * adjustedQty : 0;
                }
            }
            else
            {
                totalCost = unitPrice.HasValue ? unitPrice.Value * adjustedQty : 0;
            }

            lines.Add(new BomLine
            {
                TypeId = typeId,
                TypeName = typeName,
                IconUrl = $"https://images.evetech.net/types/{typeId}/icon?size=32",
                BaseQuantity = baseQty,
                AdjustedQuantity = adjustedQty,
                UnitPrice = unitPrice,
                TotalCost = totalCost,
                IsBuildable = isBuildable,
                MakeOrBuy = makeOrBuy,
                Depth = depth,
                Children = children,
                QuantityOnHand = materialOnHand is not null
                    ? materialOnHand.TryGetValue(typeId, out var onHand) ? onHand : 0
                    : null
            });
        }

        return lines;
    }

    private static double CalculateTotalMaterialCost(List<BomLine> lines)
    {
        double total = 0;
        foreach (var line in lines)
        {
            if (line.Children.Count > 0)
            {
                // Recursive: sum children's costs
                total += CalculateTotalMaterialCost(line.Children);
            }
            else
            {
                total += line.TotalCost;
            }
        }
        return total;
    }
}
