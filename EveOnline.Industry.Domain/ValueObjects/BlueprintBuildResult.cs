using System;
using System.Collections.Generic;
using System.Linq;

namespace EveOnline.Industry.Domain.ValueObjects;

/// <summary>
/// Whether a BOM material should be built from sub-components or purchased.
/// </summary>
public enum MakeOrBuy
{
    Buy,
    Make
}

/// <summary>
/// A single line in a Bill of Materials (BOM) tree.
/// Can be a leaf (Buy) or a parent with children (Make).
/// </summary>
public class BomLine
{
    public int TypeId { get; init; }
    public string TypeName { get; init; } = "";
    public string? IconUrl { get; init; }
    public long BaseQuantity { get; init; }
    public long AdjustedQuantity { get; init; }
    public double? UnitPrice { get; init; }
    public double TotalCost { get; init; }
    public bool IsBuildable { get; init; }
    public MakeOrBuy MakeOrBuy { get; init; }
    public int Depth { get; init; }
    public List<BomLine> Children { get; init; } = [];

    /// <summary>Quantity of this material currently in the character's inventory (null if not loaded).</summary>
    public long? QuantityOnHand { get; init; }

    /// <summary>Shortfall = max(0, AdjustedQuantity - QuantityOnHand). Null if inventory not loaded.</summary>
    public long? Deficit => QuantityOnHand.HasValue
        ? Math.Max(0, AdjustedQuantity - QuantityOnHand.Value)
        : null;

    /// <summary>True if on-hand quantity covers the required amount. Null if inventory not loaded.</summary>
    public bool? IsMaterialAvailable => QuantityOnHand.HasValue
        ? QuantityOnHand.Value >= AdjustedQuantity
        : null;

    /// <summary>
    /// Indentation string for flat DataGrid display (2 spaces per depth level).
    /// </summary>
    public string IndentedName => Depth > 0
        ? new string(' ', Depth * 4) + TypeName
        : TypeName;
}

/// <summary>
/// Complete build result for a blueprint including all BOM lines and cost summaries.
/// </summary>
public class BlueprintBuildResult
{
    public int BlueprintTypeId { get; init; }
    public string BlueprintName { get; init; } = "";
    public int ProductTypeId { get; init; }
    public string ProductName { get; init; } = "";
    public int Runs { get; init; }
    public int MeLevel { get; init; }
    public int TeLevel { get; init; }
    public FacilityProfile Facility { get; init; }

    /// <summary>The hierarchical BOM tree.</summary>
    public List<BomLine> BomTree { get; init; } = [];

    /// <summary>Flat list of all BOM lines (for DataGrid binding).</summary>
    public List<BomLine> FlatBom { get; init; } = [];

    /// <summary>Total material cost (sum of all leaf buy costs).</summary>
    public double MaterialCost { get; init; }

    /// <summary>Job installation cost.</summary>
    public double JobCost { get; init; }

    /// <summary>Total cost = MaterialCost + JobCost.</summary>
    public double TotalCost => MaterialCost + JobCost;

    /// <summary>Market sell price of the product (if available).</summary>
    public double? SellPrice { get; init; }

    /// <summary>Profit = SellPrice * Runs - TotalCost (null if no sell price).</summary>
    public double? Profit => SellPrice.HasValue ? SellPrice.Value * Runs - TotalCost : null;

    /// <summary>Total build time across all runs.</summary>
    public TimeSpan BuildTime { get; init; }

    /// <summary>ISK/hour = Profit / BuildTime.TotalHours (null if no profit or zero time).</summary>
    public double? IskPerHour => Profit.HasValue && BuildTime.TotalHours > 0
        ? Profit.Value / BuildTime.TotalHours
        : null;

    /// <summary>Per-unit cost = TotalCost / Runs.</summary>
    public double UnitCost => Runs > 0 ? TotalCost / Runs : 0;

    /// <summary>
    /// Flattens a hierarchical BOM tree into a depth-ordered list for DataGrid display.
    /// </summary>
    public static List<BomLine> FlattenBom(List<BomLine> tree)
    {
        var result = new List<BomLine>();
        FlattenRecursive(tree, result);
        return result;
    }

    private static void FlattenRecursive(List<BomLine> lines, List<BomLine> result)
    {
        foreach (var line in lines)
        {
            result.Add(line);
            if (line.Children.Count > 0)
                FlattenRecursive(line.Children, result);
        }
    }
}
