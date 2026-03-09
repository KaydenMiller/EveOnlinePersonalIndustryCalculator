using System.Collections.ObjectModel;
using System.Linq;
using EveOnline.Core.Ids;

namespace EveOnline.Industry.Services;

public enum MarketLocationType
{
    PlayerStructure,
    NpcStation
}

public class KnownStructure
{
    public StructureId StructureId { get; }
    public string Name { get; }
    public MarketLocationType LocationType { get; }
    public RegionId RegionId { get; }

    public KnownStructure(StructureId structureId, string name)
    {
        StructureId = structureId;
        Name = name;
        LocationType = MarketLocationType.PlayerStructure;
    }

    public KnownStructure(StructureId structureId, string name, RegionId regionId)
    {
        StructureId = structureId;
        Name = name;
        LocationType = MarketLocationType.NpcStation;
        RegionId = regionId;
    }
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
                var structure = s.LocationType == nameof(MarketLocationType.NpcStation)
                    ? new KnownStructure(structureId, s.Name, new RegionId(s.RegionId))
                    : new KnownStructure(structureId, s.Name);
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

    private void SaveStructures()
    {
        if (_preferencesService is null) return;

        _preferencesService.Preferences.Structures = Structures.Select(s => new SavedStructure
        {
            StructureId = s.StructureId.Value,
            Name = s.Name,
            LocationType = s.LocationType.ToString(),
            RegionId = s.RegionId.Value
        }).ToList();
        _preferencesService.Preferences.DefaultStructureId = DefaultStructure?.StructureId.Value;
        _preferencesService.Save();
    }
}
