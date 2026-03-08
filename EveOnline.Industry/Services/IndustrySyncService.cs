using System.Linq;
using System.Threading.Tasks;
using EveOnline.Industry.StaticData.Infrastructure;
using EveOnline.Esi.Client;
using EveOnline.Industry.Infrastructure.Local;

namespace EveOnline.Industry.Services;

public class IndustrySyncService
{
    private readonly EsiClient _esiClient;
    private readonly LocalDbContext _localDbContext;
    private readonly EveOnlineDbContext _eveOnlineDbContext;

    public IndustrySyncService(
        EsiClient esiClient,
        LocalDbContext localDbContext,
        EveOnlineDbContext eveOnlineDbContext)
    {
        _esiClient = esiClient;
        _localDbContext = localDbContext;
    }

    public async Task Sync()
    {
        var activities = _eveOnlineDbContext.IndustryActivities.ToList();
        var costIndices = await _esiClient.Industry.ListSolarSystemCostIndices();
        
    }
}