using System;
using System.Collections.Generic;
using EveOnline.Industry.Services;
using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;
using Serilog.Configuration;
using Serilog.Sinks.OpenTelemetry;

namespace EveOnline.Industry.Observability;

/// <summary>
/// Configures OTLP export for traces, metrics, and logs when an endpoint is available.
///
/// Priority (highest to lowest):
///   1. UserPreferences.Otlp when TelemetryEnabled = true  — user's runtime endpoint overrides everything.
///   2. OTEL_EXPORTER_OTLP_ENDPOINT environment variable   — standard OTel env var, deployment-level.
///   3. appsettings.json Telemetry:OpenTelemetry            — static deployment default.
///
/// UserPreferences.Otlp.TelemetryEnabled = false (the default) is treated as "user has not
/// configured a custom endpoint", so the static config is still consulted.
///
/// For HTTP/protobuf, signal-specific paths (/v1/traces, /v1/metrics, /v1/logs) are appended
/// explicitly since the SDK only auto-appends them when the endpoint is set via environment variable.
/// File-based export always runs regardless of this configuration.
///
/// Logs are forwarded via Serilog.Sinks.OpenTelemetry, configured directly from
/// Telemetry:OpenTelemetry:GrpcEndpoint in appsettings.json by ObservabilityBootstrapper.
/// </summary>
public static class OtlpExporterConfig
{
    /// <summary>
    /// Resolves the active OTLP endpoint using the priority chain above, configures traces
    /// and metrics via the global OTel SDK, and returns an Action that registers the OTLP
    /// log sink on a Serilog <see cref="LoggerSinkConfiguration"/>.
    /// Returns null when no endpoint is configured or all signals are disabled.
    /// Any setup exception is captured in <paramref name="configurationError"/> so the caller
    /// can log it after the Serilog logger has been initialized.
    /// </summary>
    public static Action<LoggerSinkConfiguration>? TryConfigureOtlp(
        out Exception? configurationError,
        OtlpSettings? userSettings = null,
        OtlpConfiguration? staticSettings = null,
        string? appVersion = null)
    {
        configurationError = null;

        string? grpcEndpoint;
        string? httpEndpoint;
        bool exportTraces;
        bool exportMetrics;
        bool exportLogs;

        if (userSettings is { TelemetryEnabled: true })
        {
            // User has explicitly enabled their custom endpoint — it wins.
            grpcEndpoint = string.IsNullOrWhiteSpace(userSettings.GrpcEndpoint) ? null : userSettings.GrpcEndpoint.Trim();
            httpEndpoint = string.IsNullOrWhiteSpace(userSettings.HttpEndpoint) ? null : userSettings.HttpEndpoint.Trim();
            exportTraces = userSettings.ExportTraces;
            exportMetrics = userSettings.ExportMetrics;
            exportLogs = userSettings.ExportLogs;
        }
        else
        {
            // User has not configured a custom endpoint — fall back to env var then appsettings.
            var envEndpoint = Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT");
            grpcEndpoint = envEndpoint
                ?? (string.IsNullOrWhiteSpace(staticSettings?.GrpcEndpoint) ? null : staticSettings!.GrpcEndpoint!.Trim());
            httpEndpoint = string.IsNullOrWhiteSpace(staticSettings?.HttpEndpoint) ? null : staticSettings!.HttpEndpoint!.Trim();
            exportTraces = staticSettings?.ExportTraces ?? true;
            exportMetrics = staticSettings?.ExportMetrics ?? true;
            exportLogs = staticSettings?.ExportLogs ?? true;
        }

        if (grpcEndpoint is null && httpEndpoint is null)
            return null;

        try
        {
            var baseEndpoint = grpcEndpoint ?? httpEndpoint!;
            var protocol = grpcEndpoint is not null ? OtlpExportProtocol.Grpc : OtlpExportProtocol.HttpProtobuf;

            // For HTTP/protobuf, the SDK only auto-appends signal paths when the endpoint is
            // configured via environment variable. When set in code we must append explicitly.
            string SignalEndpoint(string signal) => protocol == OtlpExportProtocol.HttpProtobuf
                ? (baseEndpoint.TrimEnd('/').EndsWith(signal, StringComparison.OrdinalIgnoreCase)
                    ? baseEndpoint
                    : baseEndpoint.TrimEnd('/') + "/" + signal.TrimStart('/'))
                : baseEndpoint;

            void ConfigureResource(ResourceBuilder r) =>
                r.AddService(
                    serviceName: "EPIC",
                    serviceVersion: appVersion,
                    serviceInstanceId: AppObservability.SessionId);

            if (exportTraces)
            {
                Sdk.CreateTracerProviderBuilder()
                    .ConfigureResource(ConfigureResource)
                    .AddSource(AppObservability.ApplicationName)
                    .AddSource("EveOnline.Esi.Client")
                    .AddOtlpExporter(o =>
                    {
                        o.Endpoint = new Uri(SignalEndpoint("v1/traces"));
                        o.Protocol = protocol;
                    })
                    .Build();
            }

            if (exportMetrics)
            {
                Sdk.CreateMeterProviderBuilder()
                    .ConfigureResource(ConfigureResource)
                    .AddMeter(AppObservability.ApplicationName)
                    .AddOtlpExporter(o =>
                    {
                        o.Endpoint = new Uri(SignalEndpoint("v1/metrics"));
                        o.Protocol = protocol;
                    })
                    .Build();
            }

            if (!exportLogs)
                return null;

            var logsEndpoint = SignalEndpoint("v1/logs");
            var serilogProtocol = protocol == OtlpExportProtocol.Grpc
                ? OtlpProtocol.Grpc
                : OtlpProtocol.HttpProtobuf;

            return writeTo => writeTo.OpenTelemetry(options =>
            {
                options.Endpoint = logsEndpoint;
                options.Protocol = serilogProtocol;
                options.ResourceAttributes = new Dictionary<string, object>
                {
                    ["service.name"] = "EPIC",
                    ["service.version"] = appVersion ?? "unknown",
                    ["service.instance.id"] = AppObservability.SessionId
                };
            });
        }
        catch (Exception ex)
        {
            configurationError = ex;
            return null;
        }
    }
}
