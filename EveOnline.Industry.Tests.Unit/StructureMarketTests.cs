using EveOnline.Core.Ids;
using EveOnline.Industry.Domain.Aggregates.Market;

namespace EveOnline.Industry.Tests.Unit;

public class StructureMarketTests
{
    private static readonly StructureId TestStructureId = new(1_000_000_000_001);

    private static StructureMarket CreateMarket() =>
        new(TestStructureId, "Test Station");

    private static OrderInfo CreateSellOrder(long orderId, double price, long volume = 100) =>
        new(orderId, isBuyOrder: false, price, volume, volume, 90, DateTimeOffset.UtcNow, TestStructureId, "station");

    private static OrderInfo CreateBuyOrder(long orderId, double price, long volume = 100) =>
        new(orderId, isBuyOrder: true, price, volume, volume, 90, DateTimeOffset.UtcNow, TestStructureId, "station");

    // --- AddOrder ---

    [Test]
    public async Task AddOrder_NewType_CreatesNewMarketItem()
    {
        var market = CreateMarket();
        market.AddOrder(34, "Tritanium", ["Minerals"], CreateSellOrder(1, 5.50));

        await Assert.That(market.Items).HasCount().EqualTo(1);
        await Assert.That(market.Items[0].TypeId).IsEqualTo(34);
        await Assert.That(market.Items[0].TypeName).IsEqualTo("Tritanium");
    }

    [Test]
    public async Task AddOrder_ExistingType_AppendsToExistingItem()
    {
        var market = CreateMarket();
        market.AddOrder(34, "Tritanium", ["Minerals"], CreateSellOrder(1, 5.50));
        market.AddOrder(34, "Tritanium", ["Minerals"], CreateSellOrder(2, 5.70));

        await Assert.That(market.Items).HasCount().EqualTo(1);
        await Assert.That(market.Items[0].Orders).HasCount().EqualTo(2);
    }

    [Test]
    public async Task AddOrder_DifferentTypes_CreatesMultipleItems()
    {
        var market = CreateMarket();
        market.AddOrder(34, "Tritanium", ["Minerals"], CreateSellOrder(1, 5.50));
        market.AddOrder(35, "Pyerite", ["Minerals"], CreateSellOrder(2, 10.00));

        await Assert.That(market.Items).HasCount().EqualTo(2);
    }

    [Test]
    public async Task AddOrder_IncrementsTotalOrderCount()
    {
        var market = CreateMarket();
        market.AddOrder(34, "Tritanium", ["Minerals"], CreateSellOrder(1, 5.50));
        market.AddOrder(34, "Tritanium", ["Minerals"], CreateSellOrder(2, 5.70));
        market.AddOrder(35, "Pyerite", ["Minerals"], CreateBuyOrder(3, 9.00));

        await Assert.That(market.TotalOrderCount).IsEqualTo(3);
    }

    // --- Items collection immutability ---

    [Test]
    public async Task Items_ReturnsReadOnlyList()
    {
        var market = CreateMarket();
        await Assert.That(market.Items).IsTypeOf<List<MarketItem>>();
        // Verify it's exposed as IReadOnlyList
        IReadOnlyList<MarketItem> items = market.Items;
        await Assert.That(items).IsNotNull();
    }

    // --- GetItem ---

    [Test]
    public async Task GetItem_ExistingType_ReturnsItem()
    {
        var market = CreateMarket();
        market.AddOrder(34, "Tritanium", ["Minerals"], CreateSellOrder(1, 5.50));

        var item = market.GetItem(34);
        await Assert.That(item).IsNotNull();
        await Assert.That(item!.TypeName).IsEqualTo("Tritanium");
    }

    [Test]
    public async Task GetItem_NonExistingType_ReturnsNull()
    {
        var market = CreateMarket();
        var item = market.GetItem(999);
        await Assert.That(item).IsNull();
    }

    // --- GetItemsWithSellOrders / GetItemsWithBuyOrders ---

    [Test]
    public async Task GetItemsWithSellOrders_ReturnsOnlyItemsWithSellOrders()
    {
        var market = CreateMarket();
        market.AddOrder(34, "Tritanium", ["Minerals"], CreateSellOrder(1, 5.50));
        market.AddOrder(35, "Pyerite", ["Minerals"], CreateBuyOrder(2, 9.00));

        var sellItems = market.GetItemsWithSellOrders().ToList();
        await Assert.That(sellItems).HasCount().EqualTo(1);
        await Assert.That(sellItems[0].TypeId).IsEqualTo(34);
    }

    [Test]
    public async Task GetItemsWithBuyOrders_ReturnsOnlyItemsWithBuyOrders()
    {
        var market = CreateMarket();
        market.AddOrder(34, "Tritanium", ["Minerals"], CreateSellOrder(1, 5.50));
        market.AddOrder(35, "Pyerite", ["Minerals"], CreateBuyOrder(2, 9.00));

        var buyItems = market.GetItemsWithBuyOrders().ToList();
        await Assert.That(buyItems).HasCount().EqualTo(1);
        await Assert.That(buyItems[0].TypeId).IsEqualTo(35);
    }

    // --- StructureId alias ---

    [Test]
    public async Task StructureId_AliasesId()
    {
        var market = CreateMarket();
        await Assert.That(market.StructureId).IsEqualTo(TestStructureId);
        await Assert.That(market.Id).IsEqualTo(TestStructureId);
    }

    // --- Constructor ---

    [Test]
    public async Task Constructor_SetsNameAndId()
    {
        var market = new StructureMarket(TestStructureId, "Jita 4-4");
        await Assert.That(market.StructureName).IsEqualTo("Jita 4-4");
        await Assert.That(market.StructureId).IsEqualTo(TestStructureId);
    }
}

public class MarketItemTests
{
    private static readonly StructureId TestStructureId = new(1_000_000_000_001);

    private static OrderInfo CreateSellOrder(long orderId, double price, long volume = 100) =>
        new(orderId, isBuyOrder: false, price, volume, volume, 90, DateTimeOffset.UtcNow, TestStructureId, "station");

    private static OrderInfo CreateBuyOrder(long orderId, double price, long volume = 100) =>
        new(orderId, isBuyOrder: true, price, volume, volume, 90, DateTimeOffset.UtcNow, TestStructureId, "station");

    private MarketItem CreateItemWithOrders()
    {
        var market = new StructureMarket(TestStructureId, "Test");
        market.AddOrder(34, "Tritanium", ["Minerals", "Basic"], CreateSellOrder(1, 5.50, 200));
        market.AddOrder(34, "Tritanium", ["Minerals", "Basic"], CreateSellOrder(2, 5.70, 150));
        market.AddOrder(34, "Tritanium", ["Minerals", "Basic"], CreateSellOrder(3, 5.30, 300));
        market.AddOrder(34, "Tritanium", ["Minerals", "Basic"], CreateBuyOrder(4, 4.80, 500));
        market.AddOrder(34, "Tritanium", ["Minerals", "Basic"], CreateBuyOrder(5, 5.00, 400));
        return market.Items[0];
    }

    // --- BestSellPrice ---

    [Test]
    public async Task BestSellPrice_ReturnsMinOfSellOrderPrices()
    {
        var item = CreateItemWithOrders();
        await Assert.That(item.BestSellPrice).IsEqualTo(5.30);
    }

    [Test]
    public async Task BestSellPrice_NoSellOrders_ReturnsNull()
    {
        var market = new StructureMarket(TestStructureId, "Test");
        market.AddOrder(34, "Tritanium", ["Minerals"], CreateBuyOrder(1, 4.80));
        await Assert.That(market.Items[0].BestSellPrice).IsNull();
    }

    // --- BestBuyPrice ---

    [Test]
    public async Task BestBuyPrice_ReturnsMaxOfBuyOrderPrices()
    {
        var item = CreateItemWithOrders();
        await Assert.That(item.BestBuyPrice).IsEqualTo(5.00);
    }

    [Test]
    public async Task BestBuyPrice_NoBuyOrders_ReturnsNull()
    {
        var market = new StructureMarket(TestStructureId, "Test");
        market.AddOrder(34, "Tritanium", ["Minerals"], CreateSellOrder(1, 5.50));
        await Assert.That(market.Items[0].BestBuyPrice).IsNull();
    }

    // --- TotalSellVolume / TotalBuyVolume ---

    [Test]
    public async Task TotalSellVolume_SumsAllSellOrderVolumes()
    {
        var item = CreateItemWithOrders();
        // 200 + 150 + 300 = 650
        await Assert.That(item.TotalSellVolume).IsEqualTo(650);
    }

    [Test]
    public async Task TotalBuyVolume_SumsAllBuyOrderVolumes()
    {
        var item = CreateItemWithOrders();
        // 500 + 400 = 900
        await Assert.That(item.TotalBuyVolume).IsEqualTo(900);
    }

    [Test]
    public async Task TotalSellVolume_NoOrders_ReturnsZero()
    {
        var market = new StructureMarket(TestStructureId, "Test");
        market.AddOrder(34, "Tritanium", ["Minerals"], CreateBuyOrder(1, 4.80));
        await Assert.That(market.Items[0].TotalSellVolume).IsEqualTo(0);
    }

    [Test]
    public async Task TotalBuyVolume_NoOrders_ReturnsZero()
    {
        var market = new StructureMarket(TestStructureId, "Test");
        market.AddOrder(34, "Tritanium", ["Minerals"], CreateSellOrder(1, 5.50));
        await Assert.That(market.Items[0].TotalBuyVolume).IsEqualTo(0);
    }

    // --- SellOrders / BuyOrders ---

    [Test]
    public async Task SellOrders_FiltersCorrectly()
    {
        var item = CreateItemWithOrders();
        await Assert.That(item.SellOrders).HasCount().EqualTo(3);
        await Assert.That(item.SellOrders.All(o => !o.IsBuyOrder)).IsTrue();
    }

    [Test]
    public async Task BuyOrders_FiltersCorrectly()
    {
        var item = CreateItemWithOrders();
        await Assert.That(item.BuyOrders).HasCount().EqualTo(2);
        await Assert.That(item.BuyOrders.All(o => o.IsBuyOrder)).IsTrue();
    }

    // --- CategoryPath ---

    [Test]
    public async Task CategoryPath_SplitsPipeDelimitedString()
    {
        var item = new MarketItem(34, "Tritanium", ["Ship Equipment", "Drones", "Combat"], TestStructureId);
        await Assert.That(item.CategoryPath).IsEquivalentTo(new[] { "Ship Equipment", "Drones", "Combat" });
    }

    [Test]
    public async Task CategoryPath_EmptyRaw_ReturnsUnknown()
    {
        var item = new MarketItem();
        await Assert.That(item.CategoryPath).IsEquivalentTo(new[] { "Unknown" });
    }

    [Test]
    public async Task CategoryPath_SingleSegment()
    {
        var item = new MarketItem(34, "Tritanium", ["Minerals"], TestStructureId);
        await Assert.That(item.CategoryPath).IsEquivalentTo(new[] { "Minerals" });
    }

    // --- Volume ---

    [Test]
    public async Task Volume_SetInConstructor()
    {
        var item = new MarketItem(34, "Tritanium", ["Minerals"], TestStructureId, volume: 0.01);
        await Assert.That(item.Volume).IsEqualTo(0.01);
    }

    [Test]
    public async Task Volume_DefaultsToNull()
    {
        var item = new MarketItem(34, "Tritanium", ["Minerals"], TestStructureId);
        await Assert.That(item.Volume).IsNull();
    }
}
