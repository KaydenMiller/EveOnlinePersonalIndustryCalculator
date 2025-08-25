using Microsoft.Extensions.Logging;
using Polly;

namespace EveOnline.Esi.Client;

public static class PollyResilienceKeys
{
    public static readonly ResiliencePropertyKey<ILogger> Logger = new("ILogger");
}

public static class PollyLoggerExtensions
{
    public static ILogger GetLogger(this ResilienceProperties context)
    {
        context.TryGetValue(PollyResilienceKeys.Logger, out var value);

        if (value is null)
            throw new ArgumentNullException(nameof(PollyResilienceKeys.Logger), "The logger was not configured correctly");
        
        return value;
    }
}