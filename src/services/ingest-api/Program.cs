using Confluent.Kafka;
using IngestApi.Features;
using OpenTelemetry.Exporter;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();
var producerConfig = new ProducerConfig
{
    BootstrapServers = builder.Configuration["Kafka:BootstrapServers"] ?? "localhost:29092",
    // Implies acks=all and drops duplicates created by an internal retry.
    EnableIdempotence = true
};

builder.Services.AddSingleton<IProducer<string, string>>(
    _ => new ProducerBuilder<string, string>(producerConfig).Build());
builder.Services.AddSingleton<MeasurementPublisher>();

// The OTLP exporter ignores the signal-specific OTEL_EXPORTER_OTLP_*_ENDPOINT variables,
// so each endpoint is set here. Absent config means no telemetry: tests push nothing.
var metricsEndpoint = builder.Configuration["Otlp:MetricsEndpoint"];
var logsEndpoint = builder.Configuration["Otlp:LogsEndpoint"];
var tracesEndpoint = builder.Configuration["Otlp:TracesEndpoint"];

if (metricsEndpoint is not null)
{
    builder.Services.AddOpenTelemetry()
        .ConfigureResource(resource => resource.AddService("ingest-api"))
        .WithMetrics(metrics => metrics
            .AddAspNetCoreInstrumentation()
            // Liveness signal: a push-only pipeline has no `up` metric, so these keep
            // flowing for as long as the process does.
            .AddRuntimeInstrumentation()
            .AddMeter(MeasurementPublisher.MeterName)
            .AddOtlpExporter(otlp =>
            {
                otlp.Endpoint = new Uri(metricsEndpoint);
                otlp.Protocol = OtlpExportProtocol.HttpProtobuf;
            }));
}

if (tracesEndpoint is not null)
{
    builder.Services.AddOpenTelemetry()
        .ConfigureResource(resource => resource.AddService("ingest-api"))
        .WithTracing(tracing => tracing
            .AddAspNetCoreInstrumentation()
            .AddSource(KafkaTracing.SourceName)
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

// First in the pipeline: every later step is inside the window it opens.
app.UseIngestionTime();

// Liveness: process is up. Readiness: ready to take traffic.
// Both are static for now; a Kafka connectivity probe belongs to readiness.
app.MapHealthChecks("/health/live");
app.MapHealthChecks("/health/ready");

app.MapIngestEndpoints();

app.Run();

// WebApplicationFactory needs a public Program; top-level statements make it internal.
public partial class Program;
