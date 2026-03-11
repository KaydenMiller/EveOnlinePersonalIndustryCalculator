using EveOnline.Industry.Infrastructure.Local.Persistance;
using EveOnline.Industry.ViewModels;

namespace EveOnline.Industry.Tests.Unit;

public class MarketCategoryNodeTests
{
    private static MarketItemSummaryRow CreateItem(string typeName, string categoryPath, long typeId = 34)
    {
        return new MarketItemSummaryRow(new MarketItemSummaryDto
        {
            TypeId = typeId,
            TypeName = typeName,
            CategoryPath = categoryPath,
            BestSellPrice = 100,
            TotalSellVolume = 1000
        });
    }

    // --- BuildTree ---

    [Test]
    public async Task BuildTree_CreatesCorrectHierarchy()
    {
        var items = new List<MarketItemSummaryRow>
        {
            CreateItem("Tritanium", "Minerals", 34),
            CreateItem("Pyerite", "Minerals", 35),
        };

        var tree = MarketCategoryNode.BuildTree(items);

        await Assert.That(tree).HasCount().EqualTo(1); // One top-level "Minerals" folder
        await Assert.That(tree[0].Name).IsEqualTo("Minerals");
        await Assert.That(tree[0].IsFolder).IsTrue();
        await Assert.That(tree[0].Children).HasCount().EqualTo(2); // Two items
    }

    [Test]
    public async Task BuildTree_MultiLevelCategories_NestsCorrectly()
    {
        var items = new List<MarketItemSummaryRow>
        {
            CreateItem("Hammerhead II", "Drones|Combat Drones|Medium", 1),
            CreateItem("Hobgoblin II", "Drones|Combat Drones|Light", 2),
        };

        var tree = MarketCategoryNode.BuildTree(items);

        // Drones > Combat Drones > Medium/Light
        await Assert.That(tree).HasCount().EqualTo(1); // "Drones"
        await Assert.That(tree[0].Name).IsEqualTo("Drones");
        await Assert.That(tree[0].Children).HasCount().EqualTo(1); // "Combat Drones"
        var combatDrones = tree[0].Children[0];
        await Assert.That(combatDrones.Name).IsEqualTo("Combat Drones");
        await Assert.That(combatDrones.Children).HasCount().EqualTo(2); // "Light" and "Medium"
    }

    [Test]
    public async Task BuildTree_SortsFoldersBeforeItems()
    {
        var items = new List<MarketItemSummaryRow>
        {
            CreateItem("Zydrine", "Minerals", 1),
            CreateItem("Tritanium", "Minerals|Basic", 2),
        };

        var tree = MarketCategoryNode.BuildTree(items);
        // Under "Minerals": folder "Basic" first, then item "Zydrine"
        var minerals = tree[0];
        await Assert.That(minerals.Children[0].IsFolder).IsTrue();
        await Assert.That(minerals.Children[0].Name).IsEqualTo("Basic");
        await Assert.That(minerals.Children[1].IsFolder).IsFalse();
        await Assert.That(minerals.Children[1].Name).IsEqualTo("Zydrine");
    }

    [Test]
    public async Task BuildTree_SortsAlphabeticallyWithinGroup()
    {
        var items = new List<MarketItemSummaryRow>
        {
            CreateItem("Zydrine", "Minerals", 1),
            CreateItem("Pyerite", "Minerals", 2),
            CreateItem("Tritanium", "Minerals", 3),
        };

        var tree = MarketCategoryNode.BuildTree(items);
        var children = tree[0].Children;
        await Assert.That(children[0].Name).IsEqualTo("Pyerite");
        await Assert.That(children[1].Name).IsEqualTo("Tritanium");
        await Assert.That(children[2].Name).IsEqualTo("Zydrine");
    }

    [Test]
    public async Task BuildTree_EmptyInput_ReturnsEmptyTree()
    {
        var tree = MarketCategoryNode.BuildTree(new List<MarketItemSummaryRow>());
        await Assert.That(tree).HasCount().EqualTo(0);
    }

    [Test]
    public async Task BuildTree_SingleLevelCategory()
    {
        var items = new List<MarketItemSummaryRow>
        {
            CreateItem("Tritanium", "Minerals", 34)
        };

        var tree = MarketCategoryNode.BuildTree(items);
        await Assert.That(tree).HasCount().EqualTo(1);
        await Assert.That(tree[0].Name).IsEqualTo("Minerals");
        await Assert.That(tree[0].Children).HasCount().EqualTo(1);
        await Assert.That(tree[0].Children[0].Name).IsEqualTo("Tritanium");
        await Assert.That(tree[0].Children[0].IsFolder).IsFalse();
    }

    [Test]
    public async Task BuildTree_MultipleTopLevelCategories()
    {
        var items = new List<MarketItemSummaryRow>
        {
            CreateItem("Tritanium", "Minerals", 34),
            CreateItem("Drake", "Ships|Battlecruisers", 24690),
        };

        var tree = MarketCategoryNode.BuildTree(items);
        await Assert.That(tree).HasCount().EqualTo(2); // "Minerals" and "Ships"
    }

    // --- BuildFilteredTree ---

    [Test]
    public async Task BuildFilteredTree_FiltersMatchingItems()
    {
        var items = new List<MarketItemSummaryRow>
        {
            CreateItem("Tritanium", "Minerals", 34),
            CreateItem("Pyerite", "Minerals", 35),
            CreateItem("Drake", "Ships|Battlecruisers", 24690),
        };

        var (tree, totalMatches) = MarketCategoryNode.BuildFilteredTree(
            items, ["Drake"], (text, pattern) => text.Contains(pattern, StringComparison.OrdinalIgnoreCase));

        await Assert.That(totalMatches).IsEqualTo(1);
        await Assert.That(tree).HasCount().EqualTo(1);
        await Assert.That(tree[0].Name).IsEqualTo("Ships");
    }

    [Test]
    public async Task BuildFilteredTree_AllFoldersExpanded()
    {
        var items = new List<MarketItemSummaryRow>
        {
            CreateItem("Hammerhead II", "Drones|Combat Drones|Medium", 1),
        };

        var (tree, _) = MarketCategoryNode.BuildFilteredTree(
            items, ["Hammerhead"], (text, pattern) => text.Contains(pattern, StringComparison.OrdinalIgnoreCase));

        // All folders should be expanded
        await Assert.That(tree[0].IsExpanded).IsTrue(); // "Drones"
        await Assert.That(tree[0].Children[0].IsExpanded).IsTrue(); // "Combat Drones"
        await Assert.That(tree[0].Children[0].Children[0].IsExpanded).IsTrue(); // "Medium"
    }

    [Test]
    public async Task BuildFilteredTree_CapsResultsAtMaxResults()
    {
        var items = new List<MarketItemSummaryRow>();
        for (int i = 0; i < 300; i++)
        {
            items.Add(CreateItem($"Item_{i}", "Category", i));
        }

        var (tree, totalMatches) = MarketCategoryNode.BuildFilteredTree(
            items, ["Item"], (text, pattern) => text.Contains(pattern, StringComparison.OrdinalIgnoreCase),
            maxResults: 200);

        await Assert.That(totalMatches).IsEqualTo(300);
        // Only 200 items should be in the tree
        var category = tree[0]; // "Category" folder
        await Assert.That(category.Children).HasCount().EqualTo(200);
    }

    [Test]
    public async Task BuildFilteredTree_NoMatches_ReturnsEmptyTree()
    {
        var items = new List<MarketItemSummaryRow>
        {
            CreateItem("Tritanium", "Minerals", 34),
        };

        var (tree, totalMatches) = MarketCategoryNode.BuildFilteredTree(
            items, ["ZZZZZ"], (text, pattern) => text.Contains(pattern, StringComparison.OrdinalIgnoreCase));

        await Assert.That(totalMatches).IsEqualTo(0);
        await Assert.That(tree).HasCount().EqualTo(0);
    }

    [Test]
    public async Task BuildFilteredTree_MultiTokenSearch_AllTokensMustMatch()
    {
        var items = new List<MarketItemSummaryRow>
        {
            CreateItem("Drake Navy Issue", "Ships|Battlecruisers", 1),
            CreateItem("Drake", "Ships|Battlecruisers", 2),
            CreateItem("Navy Scorpion", "Ships|Battleships", 3),
        };

        var (tree, totalMatches) = MarketCategoryNode.BuildFilteredTree(
            items, ["Drake", "Navy"],
            (text, pattern) => text.Contains(pattern, StringComparison.OrdinalIgnoreCase));

        // Only "Drake Navy Issue" matches both tokens
        await Assert.That(totalMatches).IsEqualTo(1);
    }

    [Test]
    public async Task BuildFilteredTree_MatchesAgainstCategory()
    {
        var items = new List<MarketItemSummaryRow>
        {
            CreateItem("Tritanium", "Minerals", 34),
            CreateItem("Drake", "Ships|Battlecruisers", 24690),
        };

        var (tree, totalMatches) = MarketCategoryNode.BuildFilteredTree(
            items, ["Minerals"],
            (text, pattern) => text.Contains(pattern, StringComparison.OrdinalIgnoreCase));

        await Assert.That(totalMatches).IsEqualTo(1);
    }

    // --- Node properties ---

    [Test]
    public async Task FolderNode_HasNoItem()
    {
        var node = new MarketCategoryNode("Minerals");
        await Assert.That(node.IsFolder).IsTrue();
        await Assert.That(node.Item).IsNull();
    }

    [Test]
    public async Task LeafNode_HasItem()
    {
        var item = CreateItem("Tritanium", "Minerals");
        var node = new MarketCategoryNode(item);
        await Assert.That(node.IsFolder).IsFalse();
        await Assert.That(node.Item).IsEqualTo(item);
        await Assert.That(node.Name).IsEqualTo("Tritanium");
    }
}
