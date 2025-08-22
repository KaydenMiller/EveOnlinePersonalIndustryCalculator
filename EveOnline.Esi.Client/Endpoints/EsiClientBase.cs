using Microsoft.Extensions.Logging;

namespace EveOnline.Esi.Client.Endpoints;

public abstract class EsiClientBase
{
    protected readonly HttpClient Client;
    protected readonly ILogger Logger;

    public EsiClientBase(
        HttpClient client,
        ILogger logger)
    {
        Client = client;
        Logger = logger;
    }
}