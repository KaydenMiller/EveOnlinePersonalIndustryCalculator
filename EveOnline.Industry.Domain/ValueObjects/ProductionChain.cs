using System;
using System.Collections.Generic;
using System.Linq;

namespace EveOnline.Industry.Domain.ValueObjects;

/// <summary>
/// Activity type for a production chain node.
/// </summary>
public enum ChainActivityType
{
    Buy,
    Manufacture,
    Invent,
    React
}

/// <summary>
/// A node in a production chain tree.
/// Each node represents a material or product, with children representing its sub-materials.
/// </summary>
public class ProductionChainNode
{
    public int TypeId { get; init; }
    public string TypeName { get; init; } = "";
    public string? IconUrl { get; init; }
    public ChainActivityType ActivityType { get; init; }
    public long Quantity { get; init; }
    public int Runs { get; init; }
    public int MeLevel { get; init; }
    public double UnitCost { get; init; }
    public double TotalCost { get; init; }
    public TimeSpan BuildTime { get; init; }
    public MakeOrBuy MakeOrBuy { get; init; }
    public int Depth { get; init; }
    public List<ProductionChainNode> Children { get; init; } = [];

    public string IndentedName => Depth > 0
        ? new string(' ', Depth * 4) + TypeName
        : TypeName;

    public string ActivityDisplayName => ActivityType switch
    {
        ChainActivityType.Buy => "Buy",
        ChainActivityType.Manufacture => "Manufacture",
        ChainActivityType.Invent => "Invent",
        ChainActivityType.React => "React",
        _ => "Unknown"
    };
}

/// <summary>
/// An aggregated item in the shopping list — represents the total of a material to purchase.
/// </summary>
public class ShoppingListItem
{
    public int TypeId { get; init; }
    public string TypeName { get; init; } = "";
    public string? IconUrl { get; init; }
    public long Quantity { get; set; }
    public double UnitPrice { get; init; }
    public double TotalCost => UnitPrice * Quantity;
    public double VolumeM3PerUnit { get; init; }
    public double TotalVolume => VolumeM3PerUnit * Quantity;
}

/// <summary>
/// A complete production chain result with cost breakdown and shopping list.
/// </summary>
public class ProductionChain
{
    public int ProductTypeId { get; init; }
    public string ProductName { get; init; } = "";
    public int Quantity { get; init; }

    /// <summary>The hierarchical production chain tree.</summary>
    public ProductionChainNode RootNode { get; init; } = new();

    /// <summary>Flat list of all nodes (for DataGrid binding).</summary>
    public List<ProductionChainNode> FlatNodes { get; init; } = [];

    /// <summary>Aggregated buy items — everything that needs to be purchased from the market.</summary>
    public List<ShoppingListItem> ShoppingList { get; init; } = [];

    /// <summary>Total cost if building everything marked as "Make".</summary>
    public double TotalBuildCost { get; init; }

    /// <summary>Total cost if buying everything from the market.</summary>
    public double TotalBuyCost { get; init; }

    /// <summary>Savings from building vs buying = TotalBuyCost - TotalBuildCost.</summary>
    public double SavedByBuilding => TotalBuyCost - TotalBuildCost;

    /// <summary>Total build time (critical path).</summary>
    public TimeSpan TotalBuildTime { get; init; }

    /// <summary>Total cargo volume of all shopping list items.</summary>
    public double TotalVolume => ShoppingList.Sum(i => i.TotalVolume);

    /// <summary>
    /// Flattens a production chain tree into a depth-ordered list.
    /// </summary>
    public static List<ProductionChainNode> FlattenChain(ProductionChainNode root)
    {
        var result = new List<ProductionChainNode>();
        FlattenRecursive(root, result);
        return result;
    }

    private static void FlattenRecursive(ProductionChainNode node, List<ProductionChainNode> result)
    {
        result.Add(node);
        foreach (var child in node.Children)
        {
            FlattenRecursive(child, result);
        }
    }

    /// <summary>
    /// Aggregates all Buy leaves in the tree into a deduplicated shopping list.
    /// </summary>
    public static List<ShoppingListItem> AggregateShoppingList(
        ProductionChainNode root,
        Func<int, double> volumeProvider)
    {
        var items = new Dictionary<int, ShoppingListItem>();
        CollectBuyLeaves(root, items, volumeProvider);
        return items.Values.OrderByDescending(i => i.TotalCost).ToList();
    }

    private static void CollectBuyLeaves(
        ProductionChainNode node,
        Dictionary<int, ShoppingListItem> items,
        Func<int, double> volumeProvider)
    {
        if (node.MakeOrBuy == MakeOrBuy.Buy && node.Children.Count == 0)
        {
            if (items.TryGetValue(node.TypeId, out var existing))
            {
                existing.Quantity += node.Quantity;
            }
            else
            {
                items[node.TypeId] = new ShoppingListItem
                {
                    TypeId = node.TypeId,
                    TypeName = node.TypeName,
                    IconUrl = node.IconUrl,
                    Quantity = node.Quantity,
                    UnitPrice = node.UnitCost,
                    VolumeM3PerUnit = volumeProvider(node.TypeId)
                };
            }
        }

        foreach (var child in node.Children)
        {
            CollectBuyLeaves(child, items, volumeProvider);
        }
    }

    /// <summary>
    /// Calculates the critical path (longest sequential build time) in the chain.
    /// </summary>
    public static TimeSpan CalculateCriticalPath(ProductionChainNode root)
    {
        if (root.Children.Count == 0)
            return root.BuildTime;

        var longestChildPath = root.Children
            .Select(CalculateCriticalPath)
            .Max();

        return root.BuildTime + longestChildPath;
    }
}
