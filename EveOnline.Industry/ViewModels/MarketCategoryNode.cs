using System.Collections.Generic;
using System.Linq;

namespace EveOnline.Industry.ViewModels;

/// <summary>
/// Tree node for the market category browser.
/// Folder nodes have children (sub-categories or items).
/// Leaf nodes have a non-null <see cref="Item"/>.
/// </summary>
public class MarketCategoryNode
{
    public string Name { get; }
    public string? IconUrl { get; }
    public MarketItemSummaryRow? Item { get; }
    public List<MarketCategoryNode> Children { get; }
    public bool IsFolder => Item is null;
    public bool IsExpanded { get; set; }

    /// <summary>Folder node.</summary>
    public MarketCategoryNode(string name)
    {
        Name = name;
        Children = new List<MarketCategoryNode>();
    }

    /// <summary>Leaf item node.</summary>
    public MarketCategoryNode(MarketItemSummaryRow item)
    {
        Name = item.TypeName;
        IconUrl = item.IconUrl;
        Item = item;
        Children = new List<MarketCategoryNode>();
    }

    /// <summary>
    /// Builds a category tree from a flat list of item summaries.
    /// Items are placed under their category path segments (pipe-delimited in the DTO).
    /// Folders are sorted alphabetically first, then items alphabetically.
    /// </summary>
    public static List<MarketCategoryNode> BuildTree(List<MarketItemSummaryRow> items)
    {
        var root = new MarketCategoryNode("Root");

        foreach (var item in items)
        {
            var current = root;
            foreach (var segment in item.CategorySegments)
            {
                var folder = current.Children.FirstOrDefault(c => c.IsFolder && c.Name == segment);
                if (folder is null)
                {
                    folder = new MarketCategoryNode(segment);
                    current.Children.Add(folder);
                }
                current = folder;
            }

            current.Children.Add(new MarketCategoryNode(item));
        }

        SortTree(root);
        return root.Children;
    }

    /// <summary>
    /// Builds a filtered tree that only includes items matching the search,
    /// along with their ancestor categories. All folders are auto-expanded.
    /// Returns the tree and the total number of matches (before capping).
    /// </summary>
    public static (List<MarketCategoryNode> Tree, int TotalMatches) BuildFilteredTree(
        List<MarketItemSummaryRow> items,
        string[] searchTokens,
        System.Func<string, string, bool> fuzzyMatch,
        int maxResults = 200)
    {
        var matching = items.Where(item =>
        {
            foreach (var token in searchTokens)
            {
                if (!fuzzyMatch(item.TypeName, token) &&
                    !fuzzyMatch(item.Category, token) &&
                    !fuzzyMatch(item.RootCategory, token))
                {
                    return false;
                }
            }
            return true;
        }).ToList();

        var totalMatches = matching.Count;

        if (totalMatches == 0)
            return (new List<MarketCategoryNode>(), 0);

        // Cap results to prevent TreeView from rendering thousands of expanded nodes
        if (matching.Count > maxResults)
            matching = matching.Take(maxResults).ToList();

        var root = new MarketCategoryNode("Root");

        foreach (var item in matching)
        {
            var current = root;
            foreach (var segment in item.CategorySegments)
            {
                var folder = current.Children.FirstOrDefault(c => c.IsFolder && c.Name == segment);
                if (folder is null)
                {
                    folder = new MarketCategoryNode(segment) { IsExpanded = true };
                    current.Children.Add(folder);
                }
                current = folder;
            }

            current.Children.Add(new MarketCategoryNode(item));
        }

        SortTree(root);
        return (root.Children, totalMatches);
    }

    private static void SortTree(MarketCategoryNode node)
    {
        if (node.Children.Count == 0)
            return;

        // Folders first (alphabetical), then items (alphabetical)
        node.Children.Sort((a, b) =>
        {
            if (a.IsFolder != b.IsFolder)
                return a.IsFolder ? -1 : 1;
            return string.Compare(a.Name, b.Name, System.StringComparison.OrdinalIgnoreCase);
        });

        foreach (var child in node.Children)
        {
            if (child.IsFolder)
                SortTree(child);
        }
    }
}
