using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.Json;
using Serilog;
using ILogger = Serilog.ILogger;

namespace EveOnline.Industry.Observability;

/// <summary>
/// ActivityListener that captures completed spans and writes them as JSON
/// to the trace Serilog logger instance.
/// </summary>
public sealed class FileTraceExporter : IDisposable
{
    private readonly ActivityListener _listener;
    private readonly ILogger _traceLogger;

    public FileTraceExporter(ILogger traceLogger)
    {
        _traceLogger = traceLogger;
        _listener = new ActivityListener
        {
            ShouldListenTo = source =>
                source.Name == AppObservability.ApplicationName ||
                source.Name == "EveOnline.Esi.Client",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = OnActivityStopped
        };
    }

    public void Start()
    {
        ActivitySource.AddActivityListener(_listener);
    }

    private void OnActivityStopped(Activity activity)
    {
        var tags = new Dictionary<string, string?>();
        foreach (var tag in activity.Tags)
        {
            tags[tag.Key] = tag.Value;
        }

        _traceLogger.Information(
            "Span {TraceId} {SpanId} {ParentSpanId} {OperationName} {DurationMs} {Status} {Tags}",
            activity.TraceId.ToString(),
            activity.SpanId.ToString(),
            activity.ParentSpanId.ToString(),
            activity.OperationName,
            activity.Duration.TotalMilliseconds,
            activity.Status.ToString(),
            JsonSerializer.Serialize(tags));
    }

    public void Dispose()
    {
        _listener.Dispose();
    }
}
