namespace EveOnline.Industry.Observability;

/// <summary>
/// Static telemetry configuration bound from appsettings.json under the "Telemetry" key.
/// Serilog logger settings (level, sinks, file size, retention) live in the standard
/// "Serilog", "SerilogTraces", and "SerilogMetrics" sections read via ReadFrom.Configuration.
/// Runtime user overrides for OTLP live in UserPreferences.Otlp and take priority.
/// </summary>
public class TelemetrySettings
{
    /// <summary>
    /// Override the base log directory shared by all three loggers.
    /// Null uses the default: %LOCALAPPDATA%/EPIC/logs.
    /// Supports environment variable expansion, e.g. "%USERPROFILE%/logs".
    /// </summary>
    public string? LogDirectory { get; set; }

    public OtlpConfiguration OpenTelemetry { get; set; } = new();
}

/// <summary>
/// Static OpenTelemetry collector configuration from appsettings.json.
/// Used when UserPreferences.Otlp.TelemetryEnabled is false (the default).
/// Set GrpcEndpoint or HttpEndpoint to enable export; leave both null to disable.
/// </summary>
public class OtlpConfiguration
{
    /// <summary>gRPC endpoint, e.g. http://otel-collector:4317</summary>
    public string? GrpcEndpoint { get; set; }

    /// <summary>HTTP/protobuf endpoint, e.g. http://otel-collector:4318</summary>
    public string? HttpEndpoint { get; set; }

    public bool ExportTraces { get; set; } = true;
    public bool ExportMetrics { get; set; } = true;
    public bool ExportLogs { get; set; } = true;
}
