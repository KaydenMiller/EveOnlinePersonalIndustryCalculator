using System.Collections.Generic;
using System.Linq;

namespace EveOnline.Industry.ViewModels;

/// <summary>
/// Tree node for the inventory location browser.
/// Root nodes are stations/locations. Leaf items are container nodes.
/// </summary>
public class InventoryLocationNode
{
    public long? LocationId { get; }
    public string Name { get; }
    public string LocationType { get; }
    public int ItemCount { get; set; }
    public int UniqueTypeCount { get; set; }
    public List<InventoryLocationNode> Children { get; } = new();
    public bool IsExpanded { get; set; }

    /// <summary>Sentinel for the "All Assets" aggregate node (LocationId = null).</summary>
    public bool IsAllAssets => LocationId is null;

    public InventoryLocationNode(long? locationId, string name, string locationType, int itemCount, int uniqueTypeCount)
    {
        LocationId = locationId;
        Name = name;
        LocationType = locationType;
        ItemCount = itemCount;
        UniqueTypeCount = uniqueTypeCount;
    }

    /// <summary>
    /// Builds a flat list of location nodes from aggregated location summaries,
    /// with an "All Assets" sentinel prepended.
    /// </summary>
    public static List<InventoryLocationNode> BuildLocationList(
        IEnumerable<(long LocationId, string? LocationName, string LocationType, int ItemCount, int UniqueTypeCount)> locations,
        int totalItemCount)
    {
        var nodes = new List<InventoryLocationNode>
        {
            new(null, $"All Assets ({totalItemCount:N0})", "all", totalItemCount, 0)
        };

        var locationNodes = locations
            .OrderBy(l => l.LocationName ?? $"Location {l.LocationId}")
            .Select(l => new InventoryLocationNode(
                l.LocationId,
                l.LocationName ?? $"Location {l.LocationId}",
                l.LocationType,
                l.ItemCount,
                l.UniqueTypeCount));

        nodes.AddRange(locationNodes);
        return nodes;
    }
}
