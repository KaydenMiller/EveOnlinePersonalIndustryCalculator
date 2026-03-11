using System;
using System.Collections.ObjectModel;
using System.Linq;
using EveOnline.Core.Ids;

namespace EveOnline.Industry.Services;

public enum MarketLocationType
{
    PlayerStructure,
    NpcStation
}

/// <summary>
/// Per-structure configuration for which price to use in comparisons.
/// </summary>
public enum PriceCompareType
{
    /// <summary>MIN(sell) — cheapest sell order (default, safest for buying).</summary>
    LowestSell,
    /// <summary>MAX(sell) — most expensive sell order.</summary>
    HighestSell,
    /// <summary>MIN(buy) — cheapest buy order.</summary>
    LowestBuy,
    /// <summary>MAX(buy) — highest buy order (best instant-sell price).</summary>
    HighestBuy
}

public class KnownStructure
{
    public StructureId StructureId { get; }
    public string Name { get; }
    public MarketLocationType LocationType { get; }
    public RegionId RegionId { get; set; }

    /// <summary>Which price to use when this structure is in the Source position.</summary>
    public PriceCompareType SourceComparePrice { get; set; }

    /// <summary>Which price to use when this structure is in the Destination position.</summary>
    public PriceCompareType DestComparePrice { get; set; }

    public KnownStructure(StructureId structureId, string name,
        PriceCompareType sourceComparePrice = PriceCompareType.LowestSell,
        PriceCompareType destComparePrice = PriceCompareType.LowestSell)
    {
        StructureId = structureId;
        Name = name;
        LocationType = MarketLocationType.PlayerStructure;
        SourceComparePrice = sourceComparePrice;
        DestComparePrice = destComparePrice;
    }

    public KnownStructure(StructureId structureId, string name, RegionId regionId,
        PriceCompareType sourceComparePrice = PriceCompareType.LowestSell,
        PriceCompareType destComparePrice = PriceCompareType.LowestSell)
    {
        StructureId = structureId;
        Name = name;
        LocationType = MarketLocationType.NpcStation;
        RegionId = regionId;
        SourceComparePrice = sourceComparePrice;
        DestComparePrice = destComparePrice;
    }

    public static string ToPriceColumn(PriceCompareType type, string alias) => type switch
    {
        PriceCompareType.LowestSell  => $"{alias}.MinSellPrice",
        PriceCompareType.HighestSell => $"{alias}.MaxSellPrice",
        PriceCompareType.LowestBuy   => $"{alias}.MinBuyPrice",
        PriceCompareType.HighestBuy  => $"{alias}.MaxBuyPrice",
        _ => $"{alias}.MinSellPrice"
    };

    public static bool IsSellType(PriceCompareType type) =>
        type is PriceCompareType.LowestSell or PriceCompareType.HighestSell;
}

public class StructureSettingsService
{
    private readonly UserPreferencesService? _preferencesService;

    public ObservableCollection<KnownStructure> Structures { get; } = new();

    public KnownStructure? DefaultStructure { get; private set; }

    public StructureSettingsService()
    {
        // Design-time constructor — use defaults
        var jita = new KnownStructure(
            new StructureId(60003760),
            "Jita IV - Moon 4 - Caldari Navy Assembly Plant",
            new RegionId(10000002));
        Structures.Add(jita);
        DefaultStructure = jita;
    }

    public StructureSettingsService(UserPreferencesService preferencesService)
    {
        _preferencesService = preferencesService;
        var saved = preferencesService.Preferences.Structures;

        if (saved.Count > 0)
        {
            foreach (var s in saved)
            {
                var structureId = new StructureId(s.StructureId);
                Enum.TryParse<PriceCompareType>(s.SourceComparePrice, out var srcPrice);
                Enum.TryParse<PriceCompareType>(s.DestComparePrice, out var dstPrice);
                var regionId = new RegionId(s.RegionId);
                var structure = s.LocationType == nameof(MarketLocationType.NpcStation)
                    ? new KnownStructure(structureId, s.Name, regionId, srcPrice, dstPrice)
                    : new KnownStructure(structureId, s.Name, srcPrice, dstPrice) { RegionId = regionId };
                Structures.Add(structure);
            }
        }
        else
        {
            ResetToDefaults();
        }

        var defaultId = preferencesService.Preferences.DefaultStructureId;
        if (defaultId.HasValue)
        {
            DefaultStructure = Structures.FirstOrDefault(s => s.StructureId.Value == defaultId.Value);
        }
    }

    public void ResetToDefaults()
    {
        Structures.Clear();
        DefaultStructure = null;

        var jita = new KnownStructure(
            new StructureId(60003760),
            "Jita IV - Moon 4 - Caldari Navy Assembly Plant",
            new RegionId(10000002));
        Structures.Add(jita);

        DefaultStructure = jita;
        SaveStructures();
    }

    public void AddStructure(StructureId id, string name)
    {
        Structures.Add(new KnownStructure(id, name));
        SaveStructures();
    }

    public void AddStructure(StructureId id, string name, RegionId regionId)
    {
        Structures.Add(new KnownStructure(id, name, regionId));
        SaveStructures();
    }

    public void RemoveStructure(KnownStructure structure)
    {
        Structures.Remove(structure);
        if (DefaultStructure == structure)
        {
            DefaultStructure = null;
        }
        SaveStructures();
    }

    public void SetDefaultStructure(KnownStructure? structure)
    {
        DefaultStructure = structure;
        SaveStructures();
    }

    public void SaveStructureComparePrice()
    {
        SaveStructures();
    }

    private void SaveStructures()
    {
        if (_preferencesService is null) return;

        _preferencesService.Preferences.Structures = Structures.Select(s => new SavedStructure
        {
            StructureId = s.StructureId.Value,
            Name = s.Name,
            LocationType = s.LocationType.ToString(),
            RegionId = s.RegionId.Value,
            SourceComparePrice = s.SourceComparePrice.ToString(),
            DestComparePrice = s.DestComparePrice.ToString()
        }).ToList();
        _preferencesService.Preferences.DefaultStructureId = DefaultStructure?.StructureId.Value;
        _preferencesService.Save();
    }
}
