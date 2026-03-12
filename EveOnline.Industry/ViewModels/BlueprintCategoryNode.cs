using System;
using System.Collections.Generic;
using System.Linq;
using EveOnline.Industry.Domain.Repositories;
using EveOnline.Industry.Helpers;

namespace EveOnline.Industry.ViewModels;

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

    /// <summary>Folder node.</summary>
    public BlueprintCategoryNode(string name)
    {
        Name = name;
        Children = new List<BlueprintCategoryNode>();
    }

    /// <summary>Leaf blueprint node.</summary>
    public BlueprintCategoryNode(BlueprintSummary blueprint)
    {
        // Display product name if available, otherwise blueprint name
        Name = blueprint.ProductName ?? blueprint.BlueprintName;
        IconUrl = blueprint.ProductTypeId.HasValue
            ? $"https://images.evetech.net/types/{blueprint.ProductTypeId}/icon?size=32"
            : null;
        Blueprint = blueprint;
        Children = new List<BlueprintCategoryNode>();
    }

    /// <summary>
    /// Builds a category tree from a flat list of blueprint summaries.
    /// Blueprints are placed under their category path segments.
    /// </summary>
    public static List<BlueprintCategoryNode> BuildTree(List<BlueprintSummary> blueprints)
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

            current.Children.Add(new BlueprintCategoryNode(bp));
        }

        SortTree(root);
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
        int maxResults = 200)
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

            current.Children.Add(new BlueprintCategoryNode(bp));
        }

        SortTree(root);
        return (root.Children, totalMatches);
    }

    private static void SortTree(BlueprintCategoryNode node)
    {
        if (node.Children.Count == 0) return;

        node.Children.Sort((a, b) =>
        {
            if (a.IsFolder != b.IsFolder)
                return a.IsFolder ? -1 : 1;
            return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
        });

        foreach (var child in node.Children)
        {
            if (child.IsFolder)
                SortTree(child);
        }
    }
}
