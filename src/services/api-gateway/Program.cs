using OpenTelemetry.Exporter;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();

// Routes live in appsettings.json: a route change is a config change, not a rebuild.
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

// The OTLP exporter ignores the signal-specific OTEL_EXPORTER_OTLP_*_ENDPOINT variables,
// so each endpoint is set here. Absent config means no telemetry.
var metricsEndpoint = builder.Configuration["Otlp:MetricsEndpoint"];
var logsEndpoint = builder.Configuration["Otlp:LogsEndpoint"];
var tracesEndpoint = builder.Configuration["Otlp:TracesEndpoint"];

if (metricsEndpoint is not null)
{
    builder.Services.AddOpenTelemetry()
        .ConfigureResource(resource => resource.AddService("api-gateway"))
        // This is the first hop of every request, so the duration measured here is the one
        // the caller sees; the ingest service only measures its own share of it.
        .WithMetrics(metrics => metrics
            .AddAspNetCoreInstrumentation()
            // Liveness signal: a push-only pipeline has no `up` metric, so these keep
            // flowing for as long as the process does.
            .AddRuntimeInstrumentation()
            .AddOtlpExporter(otlp =>
            {
                otlp.Endpoint = new Uri(metricsEndpoint);
                otlp.Protocol = OtlpExportProtocol.HttpProtobuf;
            }));
}

if (tracesEndpoint is not null)
{
    builder.Services.AddOpenTelemetry()
        .ConfigureResource(resource => resource.AddService("api-gateway"))
        .WithTracing(tracing => tracing
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddOtlpExporter(otlp =>
            {
                otlp.Endpoint = new Uri(tracesEndpoint);
                otlp.Protocol = OtlpExportProtocol.HttpProtobuf;
            }));
}

if (logsEndpoint is not null)
{
    builder.Logging.AddOpenTelemetry(logging =>
    {
        logging.IncludeFormattedMessage = true;
        logging.IncludeScopes = true;
        logging.AddOtlpExporter(otlp =>
        {
            otlp.Endpoint = new Uri(logsEndpoint);
            otlp.Protocol = OtlpExportProtocol.HttpProtobuf;
        });
    });
}

var app = builder.Build();

// Liveness: process is up. Readiness: ready to take traffic.
// Both are static for now, as on the other services.
app.MapHealthChecks("/health/live");
app.MapHealthChecks("/health/ready");

app.MapReverseProxy();

app.Run();
