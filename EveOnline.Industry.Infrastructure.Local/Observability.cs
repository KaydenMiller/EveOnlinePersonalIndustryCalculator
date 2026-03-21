using System.Diagnostics;
using System.Reflection;

namespace EveOnline.Industry.Infrastructure.Local;

/// <summary>
/// Static ActivitySource for the local infrastructure layer.
/// Follows the same pattern as EveOnline.Esi.Client/Observability.cs.
/// </summary>
internal static class InfraObservability
{
    private static readonly Assembly Assembly = Assembly.GetExecutingAssembly();
    private static readonly string ApplicationName = Assembly.GetName().Name ?? "EveOnline.Industry.Infrastructure.Local";
    private static readonly string ApplicationVersion = Assembly.GetName().Version?.ToString() ?? "unknown";

    public static readonly ActivitySource Tracer = new(ApplicationName, ApplicationVersion);

    /// <summary>Sets error status and tags on a span.</summary>
    public static Activity? RecordError(this Activity? activity, Exception exception)
    {
        if (activity is null) return null;
        activity.SetStatus(ActivityStatusCode.Error, exception.Message);
        activity.SetTag("error.type", exception.GetType().FullName);
        activity.SetTag("error.message", exception.Message);
        return activity;
    }
}
