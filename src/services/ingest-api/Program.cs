using Confluent.Kafka;
using IngestApi.Features;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;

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

// Only wired up when an OTLP target is configured, so tests and local runs without the
// observability stack push nothing.
if (!string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_METRICS_ENDPOINT"]))
{
    builder.Services.AddOpenTelemetry()
        .ConfigureResource(resource => resource.AddService("ingest-api"))
        .WithMetrics(metrics => metrics
            .AddAspNetCoreInstrumentation()
            .AddMeter(MeasurementPublisher.MeterName)
            .AddOtlpExporter());

    builder.Logging.AddOpenTelemetry(logging =>
    {
        logging.IncludeFormattedMessage = true;
        logging.IncludeScopes = true;
        logging.AddOtlpExporter();
    });
}

var app = builder.Build();

// Liveness: process is up. Readiness: ready to take traffic.
// Both are static for now; a Kafka connectivity probe belongs to readiness.
app.MapHealthChecks("/health/live");
app.MapHealthChecks("/health/ready");

app.MapIngestEndpoints();

app.Run();

// WebApplicationFactory needs a public Program; top-level statements make it internal.
public partial class Program;
