using Confluent.Kafka;
using LiveData.Features;
using OpenTelemetry.Exporter;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();

// No password here: Npgsql reads it from PGPASSWORD.
builder.Services.AddNpgsqlDataSource(
    builder.Configuration.GetConnectionString("Measurements")
    ?? "Host=localhost;Port=5432;Database=measurements;Username=postgres");

// Each feed gets its own group, named after the host: this instance reads every partition
// of its topic, starts at the tip and never commits, so a restart replays nothing to clients.
// The host name keeps a restart in the same group instead of leaving a dead one behind; two
// instances on one host would split the partitions, so scaling needs an explicit override.
var instanceId = Environment.MachineName;

ConsumerConfig FeedConfig(string feed) => new()
{
    BootstrapServers = builder.Configuration["Kafka:BootstrapServers"] ?? "localhost:29092",
    GroupId = $"live-data-{feed}-{instanceId}",
    AutoOffsetReset = AutoOffsetReset.Latest,
    EnableAutoCommit = false
};

foreach (var feed in new[] { MeasurementFeed.ConsumerKey, AlarmFeed.ConsumerKey })
{
    builder.Services.AddKeyedSingleton<IConsumer<string, string>>(
        feed, (_, key) => new ConsumerBuilder<string, string>(FeedConfig((string)key!)).Build());
}

builder.Services.AddSingleton<SubscriptionRegistry>();
builder.Services.AddSingleton<PositionSnapshot>();
builder.Services.AddSingleton<AlarmSnapshot>();
builder.Services.AddSingleton<WebSocketHandler>();
builder.Services.AddHostedService<MeasurementFeed>();
builder.Services.AddHostedService<AlarmFeed>();

// The OTLP exporter ignores the signal-specific OTEL_EXPORTER_OTLP_*_ENDPOINT variables,
// so each endpoint is set here. Absent config means no telemetry.
var metricsEndpoint = builder.Configuration["Otlp:MetricsEndpoint"];
var logsEndpoint = builder.Configuration["Otlp:LogsEndpoint"];
var tracesEndpoint = builder.Configuration["Otlp:TracesEndpoint"];

if (metricsEndpoint is not null)
{
    builder.Services.AddOpenTelemetry()
        .ConfigureResource(resource => resource.AddService("live-data"))
        .WithMetrics(metrics => metrics
            .AddAspNetCoreInstrumentation()
            // Liveness signal: a push-only pipeline has no `up` metric, so these keep
            // flowing for as long as the process does.
            .AddRuntimeInstrumentation()
            .AddMeter(LiveMetrics.MeterName)
            .AddOtlpExporter(otlp =>
            {
                otlp.Endpoint = new Uri(metricsEndpoint);
                otlp.Protocol = OtlpExportProtocol.HttpProtobuf;
            }));
}

if (tracesEndpoint is not null)
{
    builder.Services.AddOpenTelemetry()
        .ConfigureResource(resource => resource.AddService("live-data"))
        .WithTracing(tracing => tracing
            .AddSource(KafkaTracing.SourceName)
            .AddSource("Npgsql")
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
// Both are static for now, as on ingest-api.
app.MapHealthChecks("/health/live");
app.MapHealthChecks("/health/ready");

app.UseWebSockets();
app.Map("/live", (HttpContext context, WebSocketHandler handler) => handler.HandleAsync(context));

app.Run();
