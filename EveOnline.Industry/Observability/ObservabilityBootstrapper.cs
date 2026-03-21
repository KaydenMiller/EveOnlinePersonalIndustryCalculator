using System;
using System.IO;
using EveOnline.Industry.Services;
using Microsoft.Extensions.Configuration;
using Serilog;
using Serilog.Settings.Configuration;

namespace EveOnline.Industry.Observability;

public sealed record ObservabilityContext(
    TokenProviderReference TokenProviderRef,
    FileTraceExporter TraceExporter,
    FileMetricsExporter MetricsExporter);

public static class ObservabilityBootstrapper
{
    public static ObservabilityContext Configure(
        IConfiguration config,
        UserPreferencesService prefsService,
        string? appVersion)
    {
        var configuredLogDir = config["Telemetry:LogDirectory"];
        var logDirectory = string.IsNullOrWhiteSpace(configuredLogDir)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EPIC", "logs")
            : Environment.ExpandEnvironmentVariables(configuredLogDir);
        Directory.CreateDirectory(logDirectory);

        var tokenProviderRef = new TokenProviderReference();
        var userContextEnricher = new UserContextEnricher(tokenProviderRef);

        // Required for gRPC over plain HTTP (H2C) — without this, Grpc.Net.Client silently drops sends on Windows
        AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);

        var telemetry = config.GetSection("Telemetry").Get<TelemetrySettings>() ?? new TelemetrySettings();

        // Emit console diagnostics before Serilog is ready so we can see what was loaded from preferences.
        var otlp = prefsService.Preferences.Otlp;
        Console.WriteLine($"[EPIC] OTLP enabled={otlp.TelemetryEnabled} grpc={otlp.GrpcEndpoint ?? "(null)"} http={otlp.HttpEndpoint ?? "(null)"}");

        // Configure traces and metrics via the OTel SDK; also returns the resolved log sink action
        // using the same priority chain: user prefs > OTEL_EXPORTER_OTLP_ENDPOINT env var > appsettings.
        var otlpLogSinkAction = OtlpExporterConfig.TryConfigureOtlp(
            out var otlpConfigError,
            otlp,
            telemetry.OpenTelemetry,
            appVersion);

        Console.WriteLine($"[EPIC] OTLP log sink resolved: {(otlpLogSinkAction is not null ? "YES" : "NO (file-only)")}");

        var mainLogConfig = new LoggerConfiguration()
            .ReadFrom.Configuration(config)
            .Enrich.With(userContextEnricher)
            .Enrich.WithProperty("SessionId", AppObservability.SessionId);

        otlpLogSinkAction?.Invoke(mainLogConfig.WriteTo);

        Log.Logger = mainLogConfig.CreateLogger();

        if (otlpConfigError is not null)
            Log.Warning(otlpConfigError, "Failed to configure OTLP export. Falling back to file-only export");
        else if (otlpLogSinkAction is not null)
            Log.Information("EPIC startup — OTLP log export active, sending to collector");

        var traceLogger = new LoggerConfiguration()
            .ReadFrom.Configuration(config, new ConfigurationReaderOptions { SectionName = "SerilogTraces" })
            .Enrich.With(userContextEnricher)
            .Enrich.WithProperty("SessionId", AppObservability.SessionId)
            .CreateLogger();

        var metricsLogger = new LoggerConfiguration()
            .ReadFrom.Configuration(config, new ConfigurationReaderOptions { SectionName = "SerilogMetrics" })
            .Enrich.WithProperty("SessionId", AppObservability.SessionId)
            .CreateLogger();

        var traceExporter = new FileTraceExporter(traceLogger);
        traceExporter.Start();

        var metricsExporter = new FileMetricsExporter(metricsLogger);
        metricsExporter.Start();

        return new ObservabilityContext(tokenProviderRef, traceExporter, metricsExporter);
    }

}
