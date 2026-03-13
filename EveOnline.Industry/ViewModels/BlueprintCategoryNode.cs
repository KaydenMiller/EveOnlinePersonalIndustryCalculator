using System;
using System.Collections.Generic;
using System.Linq;
using EveOnline.Industry.Domain.Aggregates;
using EveOnline.Industry.Domain.Repositories;
using EveOnline.Industry.Helpers;

namespace EveOnline.Industry.ViewModels;

/// <summary>
/// Ownership info for a blueprint, aggregated across all characters.
/// </summary>
public class BlueprintOwnership
{
    public bool IsOwned { get; }
    public int BestMe { get; }
    public int BestTe { get; }
    public bool HasOriginal { get; }
    public int CopyCount { get; }
    public string Summary { get; }

    public BlueprintOwnership(List<CharacterBlueprint> owned)
    {
        IsOwned = owned.Count > 0;
        if (!IsOwned)
        {
            Summary = "Not owned";
            return;
        }

        HasOriginal = owned.Any(b => b.BlueprintType == BlueprintType.Original);
        CopyCount = owned.Count(b => b.BlueprintType == BlueprintType.Copy);
        BestMe = owned.Max(b => b.MaterialEfficiency);
        BestTe = owned.Max(b => b.TimeEfficiency);

        var parts = new List<string>();
        if (HasOriginal) parts.Add("BPO");
        if (CopyCount > 0) parts.Add($"{CopyCount} BPC{(CopyCount > 1 ? "s" : "")}");
        parts.Add($"ME {BestMe} / TE {BestTe}");
        Summary = string.Join(" | ", parts);
    }

    public static BlueprintOwnership NotOwned { get; } = new(new List<CharacterBlueprint>());
}

/// <summary>
/// Tree node for the blueprint category browser.
/// Folder nodes have children (sub-categories or blueprints).
/// Leaf nodes have a non-null <see cref="Blueprint"/>.
/// </summary>
public class BlueprintCategoryNode
{
    public string Name { get; }
    public string? IconUrl { get; }
    public BlueprintSummary? Blueprint { get; }
    public List<BlueprintCategoryNode> Children { get; }
    public bool IsFolder => Blueprint is null;
    public bool IsExpanded { get; set; }
    public BlueprintOwnership Ownership { get; set; } = BlueprintOwnership.NotOwned;

    /// <summary>True for leaf blueprint nodes that are not owned by any character.</summary>
    public bool IsUnowned => !IsFolder && !Ownership.IsOwned;

    /// <summary>Folder node.</summary>
    public BlueprintCategoryNode(string name)
    {
        Name = name;
        Children = new List<BlueprintCategoryNode>();
    }

    /// <summary>Leaf blueprint node.</summary>
    public BlueprintCategoryNode(BlueprintSummary blueprint, BlueprintOwnership? ownership = null)
    {
        // Display product name if available, otherwise blueprint name
        Name = blueprint.ProductName ?? blueprint.BlueprintName;
        IconUrl = blueprint.ProductTypeId.HasValue
            ? $"https://images.evetech.net/types/{blueprint.ProductTypeId}/icon?size=32"
            : null;
        Blueprint = blueprint;
        Children = new List<BlueprintCategoryNode>();
        Ownership = ownership ?? BlueprintOwnership.NotOwned;
    }

    /// <summary>
    /// Builds a category tree from a flat list of blueprint summaries.
    /// Owned blueprints are sorted first within their category.
    /// </summary>
    public static List<BlueprintCategoryNode> BuildTree(
        List<BlueprintSummary> blueprints,
        Dictionary<int, BlueprintOwnership>? ownershipLookup = null)
    {
        var root = new BlueprintCategoryNode("Root");

        foreach (var bp in blueprints)
        {
            var current = root;
            foreach (var segment in bp.CategorySegments)
            {
                var folder = current.Children.FirstOrDefault(c => c.IsFolder && c.Name == segment);
                if (folder is null)
                {
                    folder = new BlueprintCategoryNode(segment);
                    current.Children.Add(folder);
                }
                current = folder;
            }

            var ownership = ownershipLookup is not null &&
                            ownershipLookup.TryGetValue(bp.BlueprintTypeId, out var o)
                ? o
                : null;
            current.Children.Add(new BlueprintCategoryNode(bp, ownership));
        }

        SortTree(root, ownershipLookup is not null);
        return root.Children;
    }

    /// <summary>
    /// Builds a filtered tree matching search tokens, capped at maxResults.
    /// Returns (tree, totalMatches).
    /// </summary>
    public static (List<BlueprintCategoryNode> Tree, int TotalMatches) BuildFilteredTree(
        List<BlueprintSummary> blueprints,
        string[] searchTokens,
        Func<string, string, bool> fuzzyMatch,
        int maxResults = 200,
        Dictionary<int, BlueprintOwnership>? ownershipLookup = null)
    {
        var matching = blueprints.Where(bp =>
        {
            var searchName = bp.ProductName ?? bp.BlueprintName;
            foreach (var token in searchTokens)
            {
                if (!fuzzyMatch(searchName, token) &&
                    (bp.CategoryPath is null || !fuzzyMatch(bp.CategoryPath, token)))
                {
                    return false;
                }
            }
            return true;
        }).ToList();

        var totalMatches = matching.Count;

        if (totalMatches == 0)
            return (new List<BlueprintCategoryNode>(), 0);

        if (matching.Count > maxResults)
            matching = matching.Take(maxResults).ToList();

        var root = new BlueprintCategoryNode("Root");

        foreach (var bp in matching)
        {
            var current = root;
            foreach (var segment in bp.CategorySegments)
            {
                var folder = current.Children.FirstOrDefault(c => c.IsFolder && c.Name == segment);
                if (folder is null)
                {
                    folder = new BlueprintCategoryNode(segment) { IsExpanded = true };
                    current.Children.Add(folder);
                }
                current = folder;
            }

            var ownership = ownershipLookup is not null &&
                            ownershipLookup.TryGetValue(bp.BlueprintTypeId, out var o)
                ? o
                : null;
            current.Children.Add(new BlueprintCategoryNode(bp, ownership));
        }

        SortTree(root, ownershipLookup is not null);
        return (root.Children, totalMatches);
    }

    private static void SortTree(BlueprintCategoryNode node, bool sortOwnedFirst)
    {
        if (node.Children.Count == 0) return;

        node.Children.Sort((a, b) =>
        {
            // Folders always first
            if (a.IsFolder != b.IsFolder)
                return a.IsFolder ? -1 : 1;

            // Within leaf nodes, owned first if we have ownership data
            if (sortOwnedFirst && !a.IsFolder && !b.IsFolder)
            {
                var aOwned = a.Ownership.IsOwned;
                var bOwned = b.Ownership.IsOwned;
                if (aOwned != bOwned)
                    return aOwned ? -1 : 1;
            }

            return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
        });

        foreach (var child in node.Children)
        {
            if (child.IsFolder)
                SortTree(child, sortOwnedFirst);
        }
    }
}
