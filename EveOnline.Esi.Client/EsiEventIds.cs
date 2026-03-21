using Microsoft.Extensions.Logging;

namespace EveOnline.Esi.Client;

/// <summary>
/// Structured log event IDs for CCP ESI-related events.
/// Range 1000–1099 reserved for ESI telemetry.
/// </summary>
public static class EsiEventIds
{
    public static readonly EventId RateLimitExceeded      = new(1000, "ESI.RateLimitExceeded");
    public static readonly EventId ErrorLimitApproaching  = new(1001, "ESI.ErrorLimitApproaching");
    public static readonly EventId CircuitBreakerOpened   = new(1002, "ESI.CircuitBreakerOpened");
    public static readonly EventId CircuitBreakerReset    = new(1003, "ESI.CircuitBreakerReset");
    public static readonly EventId RequestRetried         = new(1004, "ESI.RequestRetried");
}
