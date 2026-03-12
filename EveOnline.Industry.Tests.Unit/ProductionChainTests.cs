using EveOnline.Industry.Domain.ValueObjects;

namespace EveOnline.Industry.Tests.Unit;

public class ProductionChainTests
{
    // --- FlattenChain ---

    [Test]
    public async Task FlattenChain_SingleNode_ReturnsSelf()
    {
        var root = CreateBuyNode("Tritanium", typeId: 34, quantity: 1000, depth: 0);

        var flat = ProductionChain.FlattenChain(root);

        await Assert.That(flat).HasCount().EqualTo(1);
        await Assert.That(flat[0].TypeName).IsEqualTo("Tritanium");
    }

    [Test]
    public async Task FlattenChain_WithChildren_DepthFirst()
    {
        var child1 = CreateBuyNode("Tritanium", 34, 1000, 1);
        var child2 = CreateBuyNode("Pyerite", 35, 500, 1);
        var root = new ProductionChainNode
        {
            TypeId = 24692,
            TypeName = "Drake",
            ActivityType = ChainActivityType.Manufacture,
            Quantity = 1,
            MakeOrBuy = MakeOrBuy.Make,
            Depth = 0,
            Children = [child1, child2]
        };

        var flat = ProductionChain.FlattenChain(root);

        await Assert.That(flat).HasCount().EqualTo(3);
        await Assert.That(flat[0].TypeName).IsEqualTo("Drake");
        await Assert.That(flat[1].TypeName).IsEqualTo("Tritanium");
        await Assert.That(flat[2].TypeName).IsEqualTo("Pyerite");
    }

    [Test]
    public async Task FlattenChain_NestedChildren_CorrectOrder()
    {
        var grandchild = CreateBuyNode("Tritanium", 34, 2000, 2);
        var child = new ProductionChainNode
        {
            TypeId = 11399,
            TypeName = "Graviton Pulse Generator",
            ActivityType = ChainActivityType.Manufacture,
            MakeOrBuy = MakeOrBuy.Make,
            Quantity = 10,
            Depth = 1,
            Children = [grandchild]
        };
        var sibling = CreateBuyNode("Pyerite", 35, 500, 1);
        var root = new ProductionChainNode
        {
            TypeId = 24692,
            TypeName = "Drake",
            ActivityType = ChainActivityType.Manufacture,
            MakeOrBuy = MakeOrBuy.Make,
            Quantity = 1,
            Depth = 0,
            Children = [child, sibling]
        };

        var flat = ProductionChain.FlattenChain(root);

        await Assert.That(flat).HasCount().EqualTo(4);
        await Assert.That(flat[0].TypeName).IsEqualTo("Drake");
        await Assert.That(flat[1].TypeName).IsEqualTo("Graviton Pulse Generator");
        await Assert.That(flat[2].TypeName).IsEqualTo("Tritanium");
        await Assert.That(flat[3].TypeName).IsEqualTo("Pyerite");
    }

    // --- AggregateShoppingList ---

    [Test]
    public async Task AggregateShoppingList_BuyLeaves_Collected()
    {
        var child1 = CreateBuyNode("Tritanium", 34, 1000, 1, unitCost: 5.0);
        var child2 = CreateBuyNode("Pyerite", 35, 500, 1, unitCost: 10.0);
        var root = new ProductionChainNode
        {
            TypeId = 24692,
            TypeName = "Drake",
            ActivityType = ChainActivityType.Manufacture,
            MakeOrBuy = MakeOrBuy.Make,
            Depth = 0,
            Children = [child1, child2]
        };

        var list = ProductionChain.AggregateShoppingList(root, _ => 0.01);

        await Assert.That(list).HasCount().EqualTo(2);
    }

    [Test]
    public async Task AggregateShoppingList_DuplicateTypes_Merged()
    {
        var child1 = CreateBuyNode("Tritanium", 34, 1000, 1, unitCost: 5.0);
        var child2 = CreateBuyNode("Tritanium", 34, 2000, 1, unitCost: 5.0);
        var root = new ProductionChainNode
        {
            TypeId = 24692,
            TypeName = "Drake",
            ActivityType = ChainActivityType.Manufacture,
            MakeOrBuy = MakeOrBuy.Make,
            Depth = 0,
            Children = [child1, child2]
        };

        var list = ProductionChain.AggregateShoppingList(root, _ => 0.01);

        await Assert.That(list).HasCount().EqualTo(1);
        await Assert.That(list[0].Quantity).IsEqualTo(3000L);
    }

    [Test]
    public async Task AggregateShoppingList_MakeNodes_NotCollected()
    {
        var grandchild = CreateBuyNode("Tritanium", 34, 2000, 2, unitCost: 5.0);
        var child = new ProductionChainNode
        {
            TypeId = 11399,
            TypeName = "Component",
            ActivityType = ChainActivityType.Manufacture,
            MakeOrBuy = MakeOrBuy.Make,
            Quantity = 10,
            Depth = 1,
            Children = [grandchild]
        };
        var root = new ProductionChainNode
        {
            TypeId = 24692,
            TypeName = "Drake",
            ActivityType = ChainActivityType.Manufacture,
            MakeOrBuy = MakeOrBuy.Make,
            Depth = 0,
            Children = [child]
        };

        var list = ProductionChain.AggregateShoppingList(root, _ => 0.01);

        // Only Tritanium should be collected (the buy leaf), not Component (make node)
        await Assert.That(list).HasCount().EqualTo(1);
        await Assert.That(list[0].TypeName).IsEqualTo("Tritanium");
    }

    [Test]
    public async Task AggregateShoppingList_OrderedByCost()
    {
        var child1 = CreateBuyNode("Tritanium", 34, 100, 1, unitCost: 5.0);   // Total: 500
        var child2 = CreateBuyNode("Pyerite", 35, 100, 1, unitCost: 100.0);   // Total: 10,000
        var child3 = CreateBuyNode("Mexallon", 36, 100, 1, unitCost: 50.0);   // Total: 5,000
        var root = new ProductionChainNode
        {
            TypeId = 1,
            TypeName = "Product",
            ActivityType = ChainActivityType.Manufacture,
            MakeOrBuy = MakeOrBuy.Make,
            Depth = 0,
            Children = [child1, child2, child3]
        };

        var list = ProductionChain.AggregateShoppingList(root, _ => 0.01);

        // Should be ordered by TotalCost descending
        await Assert.That(list[0].TypeName).IsEqualTo("Pyerite");
        await Assert.That(list[1].TypeName).IsEqualTo("Mexallon");
        await Assert.That(list[2].TypeName).IsEqualTo("Tritanium");
    }

    // --- CalculateCriticalPath ---

    [Test]
    public async Task CalculateCriticalPath_LeafNode_OwnBuildTime()
    {
        var node = new ProductionChainNode
        {
            TypeId = 34,
            TypeName = "Tritanium",
            MakeOrBuy = MakeOrBuy.Buy,
            BuildTime = TimeSpan.FromMinutes(0),
            Children = []
        };

        var path = ProductionChain.CalculateCriticalPath(node);

        await Assert.That(path).IsEqualTo(TimeSpan.Zero);
    }

    [Test]
    public async Task CalculateCriticalPath_SingleLevel_SumOfLongest()
    {
        var child1 = new ProductionChainNode
        {
            TypeId = 1, TypeName = "Fast", BuildTime = TimeSpan.FromMinutes(30), Children = []
        };
        var child2 = new ProductionChainNode
        {
            TypeId = 2, TypeName = "Slow", BuildTime = TimeSpan.FromMinutes(120), Children = []
        };
        var root = new ProductionChainNode
        {
            TypeId = 3, TypeName = "Product", BuildTime = TimeSpan.FromMinutes(60),
            Children = [child1, child2]
        };

        var path = ProductionChain.CalculateCriticalPath(root);

        // root(60) + max(child1(30), child2(120)) = 60 + 120 = 180 minutes
        await Assert.That(path).IsEqualTo(TimeSpan.FromMinutes(180));
    }

    [Test]
    public async Task CalculateCriticalPath_MultiLevel()
    {
        var grandchild = new ProductionChainNode
        {
            TypeId = 1, TypeName = "Raw", BuildTime = TimeSpan.FromMinutes(45), Children = []
        };
        var child = new ProductionChainNode
        {
            TypeId = 2, TypeName = "Component", BuildTime = TimeSpan.FromMinutes(90),
            Children = [grandchild]
        };
        var root = new ProductionChainNode
        {
            TypeId = 3, TypeName = "Product", BuildTime = TimeSpan.FromMinutes(60),
            Children = [child]
        };

        var path = ProductionChain.CalculateCriticalPath(root);

        // root(60) + child(90) + grandchild(45) = 195 minutes
        await Assert.That(path).IsEqualTo(TimeSpan.FromMinutes(195));
    }

    // --- ChainActivityType ---

    [Test]
    public async Task ChainActivityType_DisplayNames()
    {
        var buy = new ProductionChainNode { ActivityType = ChainActivityType.Buy };
        var mfg = new ProductionChainNode { ActivityType = ChainActivityType.Manufacture };
        var invent = new ProductionChainNode { ActivityType = ChainActivityType.Invent };
        var react = new ProductionChainNode { ActivityType = ChainActivityType.React };

        await Assert.That(buy.ActivityDisplayName).IsEqualTo("Buy");
        await Assert.That(mfg.ActivityDisplayName).IsEqualTo("Manufacture");
        await Assert.That(invent.ActivityDisplayName).IsEqualTo("Invent");
        await Assert.That(react.ActivityDisplayName).IsEqualTo("React");
    }

    // --- IndentedName ---

    [Test]
    public async Task IndentedName_Depth0_NoIndent()
    {
        var node = new ProductionChainNode { TypeName = "Drake", Depth = 0 };
        await Assert.That(node.IndentedName).IsEqualTo("Drake");
    }

    [Test]
    public async Task IndentedName_Depth1_FourSpaces()
    {
        var node = new ProductionChainNode { TypeName = "Tritanium", Depth = 1 };
        await Assert.That(node.IndentedName).IsEqualTo("    Tritanium");
    }

    [Test]
    public async Task IndentedName_Depth2_EightSpaces()
    {
        var node = new ProductionChainNode { TypeName = "Raw Material", Depth = 2 };
        await Assert.That(node.IndentedName).IsEqualTo("        Raw Material");
    }

    // --- ShoppingListItem ---

    [Test]
    public async Task ShoppingListItem_TotalCost()
    {
        var item = new ShoppingListItem
        {
            TypeId = 34,
            TypeName = "Tritanium",
            Quantity = 1000,
            UnitPrice = 5.50
        };

        await Assert.That(item.TotalCost).IsEqualTo(5500.0);
    }

    [Test]
    public async Task ShoppingListItem_TotalVolume()
    {
        var item = new ShoppingListItem
        {
            TypeId = 34,
            TypeName = "Tritanium",
            Quantity = 1000,
            VolumeM3PerUnit = 0.01
        };

        await Assert.That(item.TotalVolume).IsEqualTo(10.0);
    }

    // --- ProductionChain summary ---

    [Test]
    public async Task ProductionChain_SavedByBuilding()
    {
        var chain = new ProductionChain
        {
            TotalBuildCost = 1_000_000,
            TotalBuyCost = 1_500_000
        };

        await Assert.That(chain.SavedByBuilding).IsEqualTo(500_000.0);
    }

    [Test]
    public async Task ProductionChain_TotalVolume_SumsShoppingList()
    {
        var chain = new ProductionChain
        {
            ShoppingList =
            [
                new ShoppingListItem { Quantity = 100, VolumeM3PerUnit = 0.01 },  // 1.0
                new ShoppingListItem { Quantity = 50, VolumeM3PerUnit = 10.0 }     // 500.0
            ]
        };

        await Assert.That(chain.TotalVolume).IsEqualTo(501.0);
    }

    // --- Helpers ---

    private static ProductionChainNode CreateBuyNode(
        string name, int typeId, long quantity, int depth, double unitCost = 0)
    {
        return new ProductionChainNode
        {
            TypeId = typeId,
            TypeName = name,
            ActivityType = ChainActivityType.Buy,
            Quantity = quantity,
            UnitCost = unitCost,
            TotalCost = unitCost * quantity,
            MakeOrBuy = MakeOrBuy.Buy,
            Depth = depth,
            Children = []
        };
    }
}
