using System.Collections.ObjectModel;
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
    public ObservableCollection<KnownStructure> Structures { get; } = new()
    {
        new KnownStructure(
            new StructureId(60003760),
            "Jita IV - Moon 4 - Caldari Navy Assembly Plant",
            new RegionId(10000002))
    };

    public void AddStructure(StructureId id, string name)
    {
        Structures.Add(new KnownStructure(id, name));
    }

    public void AddStructure(StructureId id, string name, RegionId regionId)
    {
        Structures.Add(new KnownStructure(id, name, regionId));
    }

    public void RemoveStructure(KnownStructure structure)
    {
        Structures.Remove(structure);
    }
}
