using System;
using System.Collections.Generic;
using System.Diagnostics.Metrics;
using System.Linq;
using System.Threading;
using ILogger = Serilog.ILogger;

namespace EveOnline.Industry.Observability;

/// <summary>
/// MeterListener + periodic timer that flushes metric snapshots as JSON
/// to the metrics Serilog logger instance.
/// </summary>
public sealed class FileMetricsExporter : IDisposable
{
    private readonly MeterListener _listener;
    private readonly ILogger _metricsLogger;
    private readonly Timer _flushTimer;
    private readonly Dictionary<string, double> _counterSnapshots = new();
    private readonly Dictionary<string, List<double>> _histogramSnapshots = new();
    private readonly object _lock = new();

    public FileMetricsExporter(ILogger metricsLogger, TimeSpan? flushInterval = null)
    {
        _metricsLogger = metricsLogger;
        _listener = new MeterListener();
        _listener.InstrumentPublished = OnInstrumentPublished;
        _listener.SetMeasurementEventCallback<long>(OnMeasurementLong);
        _listener.SetMeasurementEventCallback<double>(OnMeasurementDouble);

        var interval = flushInterval ?? TimeSpan.FromSeconds(60);
        _flushTimer = new Timer(_ => Flush(), null, interval, interval);
    }

    public void Start()
    {
        _listener.Start();
    }

    private void OnInstrumentPublished(Instrument instrument, MeterListener listener)
    {
        if (instrument.Meter.Name == AppObservability.ApplicationName)
        {
            listener.EnableMeasurementEvents(instrument);
        }
    }

    private void OnMeasurementLong(Instrument instrument, long measurement,
        ReadOnlySpan<KeyValuePair<string, object?>> tags, object? state)
    {
        RecordValue(instrument, measurement);
    }

    private void OnMeasurementDouble(Instrument instrument, double measurement,
        ReadOnlySpan<KeyValuePair<string, object?>> tags, object? state)
    {
        RecordValue(instrument, measurement);
    }

    private void RecordValue(Instrument instrument, double value)
    {
        lock (_lock)
        {
            if (instrument is Counter<long> or Counter<double>)
            {
                _counterSnapshots.TryGetValue(instrument.Name, out var current);
                _counterSnapshots[instrument.Name] = current + value;
            }
            else if (instrument is Histogram<double> or Histogram<long>)
            {
                if (!_histogramSnapshots.TryGetValue(instrument.Name, out var values))
                {
                    values = [];
                    _histogramSnapshots[instrument.Name] = values;
                }
                values.Add(value);
            }
        }
    }

    private void Flush()
    {
        Dictionary<string, double> counters;
        Dictionary<string, List<double>> histograms;

        lock (_lock)
        {
            counters = new Dictionary<string, double>(_counterSnapshots);
            histograms = _histogramSnapshots.ToDictionary(
                kvp => kvp.Key,
                kvp => new List<double>(kvp.Value));
            _histogramSnapshots.Clear();
        }

        var timestamp = DateTimeOffset.UtcNow;

        foreach (var (name, value) in counters)
        {
            _metricsLogger.Information(
                "Metric {MetricName} {MetricType} {Value} {Timestamp}",
                name, "counter", value, timestamp);
        }

        foreach (var (name, values) in histograms)
        {
            if (values.Count == 0) continue;

            var avg = values.Average();
            var min = values.Min();
            var max = values.Max();
            var count = values.Count;

            _metricsLogger.Information(
                "Metric {MetricName} {MetricType} {Count} {Min} {Max} {Avg} {Timestamp}",
                name, "histogram", count, min, max, avg, timestamp);
        }
    }

    public void Dispose()
    {
        _flushTimer.Dispose();
        Flush(); // Final flush
        _listener.Dispose();
    }
}
