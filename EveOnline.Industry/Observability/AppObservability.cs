using System;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Reflection;

namespace EveOnline.Industry.Observability;

/// <summary>
/// Static ActivitySource and Meter for the EPIC app layer.
/// Mirrors the pattern in EveOnline.Esi.Client/Observability.cs.
/// </summary>
public static class AppObservability
{
    private static readonly Assembly Assembly = Assembly.GetExecutingAssembly();
    public static readonly string ApplicationName = Assembly.GetName().Name ?? "EveOnline.Industry";
    private static readonly string ApplicationVersion = Assembly.GetName().Version?.ToString() ?? "unknown";
    public static readonly string SessionId = Guid.NewGuid().ToString();

    public static readonly ActivitySource Tracer = new(ApplicationName, ApplicationVersion);
    public static readonly Meter AppMeter = new(ApplicationName, ApplicationVersion);

    // Counters
    public static readonly Counter<long> EsiRequestsCounter =
        AppMeter.CreateCounter<long>("esi.requests", description: "Total ESI requests made");

    public static readonly Counter<long> DbQueriesCounter =
        AppMeter.CreateCounter<long>("db.queries", description: "Total database queries executed");

    public static readonly Counter<long> SyncOperationsCounter =
        AppMeter.CreateCounter<long>("sync.operations", description: "Total sync operations started");

    public static readonly Counter<long> SyncErrorsCounter =
        AppMeter.CreateCounter<long>("sync.errors", description: "Total sync operation errors");

    // Histograms
    public static readonly Histogram<double> EsiRequestDuration =
        AppMeter.CreateHistogram<double>("esi.request.duration", "ms", "ESI request duration in milliseconds");

    public static readonly Histogram<double> DbQueryDuration =
        AppMeter.CreateHistogram<double>("db.query.duration", "ms", "Database query duration in milliseconds");

    public static readonly Histogram<double> SyncDuration =
        AppMeter.CreateHistogram<double>("sync.duration", "ms", "Sync operation duration in milliseconds");
}
