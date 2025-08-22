using EveOnline.Esi.Client.Endpoints.Industry;
using EveOnline.Esi.Client.Endpoints.Market;
using EveOnline.Esi.Client.Endpoints.Skills;
using EveOnline.Esi.Client.Endpoints.Wallet;

namespace EveOnline.Esi.Client;

public class EsiClient
{
    public IndustryClient Industry { get; }
    public MarketClient Market { get; }
    public SkillClient Skills { get; }
    public WalletClient Wallet { get; }

    public EsiClient(
        IndustryClient industryClient,
        MarketClient marketClient,
        SkillClient skillClient,
        WalletClient walletClient)
    {
        Industry = industryClient;
        Market = marketClient;
        Skills = skillClient;
        Wallet = walletClient;
    }
}