using EveOnline.Esi.Client.Endpoints.Industry;
using EveOnline.Esi.Client.Endpoints.Market;
using EveOnline.Esi.Client.Endpoints.Search;
using EveOnline.Esi.Client.Endpoints.Skills;
using EveOnline.Esi.Client.Endpoints.Ui;
using EveOnline.Esi.Client.Endpoints.Universe;
using EveOnline.Esi.Client.Endpoints.Wallet;

namespace EveOnline.Esi.Client;

public class EsiClient
{
    public IndustryClient Industry { get; }
    public MarketClient Market { get; }
    public SearchClient Search { get; }
    public SkillClient Skills { get; }
    public UiClient Ui { get; }
    public UniverseClient Universe { get; }
    public WalletClient Wallet { get; }

    public EsiClient(
        IndustryClient industryClient,
        MarketClient marketClient,
        SearchClient searchClient,
        SkillClient skillClient,
        UiClient uiClient,
        UniverseClient universeClient,
        WalletClient walletClient)
    {
        Industry = industryClient;
        Market = marketClient;
        Search = searchClient;
        Skills = skillClient;
        Ui = uiClient;
        Universe = universeClient;
        Wallet = walletClient;
    }
}