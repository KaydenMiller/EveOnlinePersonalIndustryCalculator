using System;
using System.IO;
using EveOnline.Industry.Services;
using Microsoft.Extensions.Configuration;
using Serilog;
using Serilog.Settings.Configuration;
using Serilog.Sinks.OpenTelemetry;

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

        // Configure traces and metrics via the OTel SDK
        OtlpExporterConfig.TryConfigureOtlp(
            out var otlpConfigError,
            prefsService.Preferences.Otlp,
            telemetry.OpenTelemetry,
            appVersion);

        var mainLogConfig = new LoggerConfiguration()
            .ReadFrom.Configuration(config)
            .Enrich.With(userContextEnricher);

        // Read the OTLP gRPC endpoint directly from config and wire up the log sink.
        // Same endpoint used by OtlpExporterConfig for traces/metrics — single source of truth.
        var grpcLogEndpoint = config["Telemetry:OpenTelemetry:GrpcEndpoint"];
        if (!string.IsNullOrWhiteSpace(grpcLogEndpoint))
            mainLogConfig.WriteTo.OpenTelemetry(endpoint: grpcLogEndpoint, protocol: OtlpProtocol.Grpc);

        Log.Logger = mainLogConfig.CreateLogger();

        if (otlpConfigError is not null)
            Log.Warning(otlpConfigError, "Failed to configure OTLP export. Falling back to file-only export");
        else if (!string.IsNullOrWhiteSpace(grpcLogEndpoint))
            Log.Information("OTLP export active (logs via Serilog.Sinks.OpenTelemetry, traces/metrics via OTel SDK)");

        var traceLogger = new LoggerConfiguration()
            .ReadFrom.Configuration(config, new ConfigurationReaderOptions { SectionName = "SerilogTraces" })
            .Enrich.With(userContextEnricher)
            .CreateLogger();

        var metricsLogger = new LoggerConfiguration()
            .ReadFrom.Configuration(config, new ConfigurationReaderOptions { SectionName = "SerilogMetrics" })
            .CreateLogger();

        var traceExporter = new FileTraceExporter(traceLogger);
        traceExporter.Start();

        var metricsExporter = new FileMetricsExporter(metricsLogger);
        metricsExporter.Start();

        return new ObservabilityContext(tokenProviderRef, traceExporter, metricsExporter);
    }

}
