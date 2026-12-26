using Confluent.Kafka;
using MeasurementConsumer.Features;
using OpenTelemetry.Exporter;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

var builder = Host.CreateApplicationBuilder(args);

// No password here: Npgsql reads it from PGPASSWORD.
builder.Services.AddNpgsqlDataSource(
    builder.Configuration.GetConnectionString("Measurements")
    ?? "Host=localhost;Port=5432;Database=measurements;Username=postgres");

var consumerConfig = new ConsumerConfig
{
    BootstrapServers = builder.Configuration["Kafka:BootstrapServers"] ?? "localhost:29092",
    GroupId = "measurement-store",
    AutoOffsetReset = AutoOffsetReset.Earliest,
    // Committed by hand once the row is written; see ConsumerWorker.
    EnableAutoCommit = false
};

builder.Services.AddSingleton<IConsumer<string, string>>(
    _ => new ConsumerBuilder<string, string>(consumerConfig).Build());
builder.Services.AddSingleton<MeasurementStore>();
builder.Services.AddHostedService<ConsumerWorker>();

// The OTLP exporter ignores the signal-specific OTEL_EXPORTER_OTLP_*_ENDPOINT variables,
// so each endpoint is set here. Absent config means no telemetry.
var metricsEndpoint = builder.Configuration["Otlp:MetricsEndpoint"];
var logsEndpoint = builder.Configuration["Otlp:LogsEndpoint"];
var tracesEndpoint = builder.Configuration["Otlp:TracesEndpoint"];

if (metricsEndpoint is not null)
{
    builder.Services.AddOpenTelemetry()
        .ConfigureResource(resource => resource.AddService("measurement-consumer"))
        .WithMetrics(metrics => metrics
            // Liveness signal: a push-only pipeline has no `up` metric, so these keep
            // flowing for as long as the process does.
            .AddRuntimeInstrumentation()
            .AddMeter(MeasurementStore.MeterName)
            .AddOtlpExporter(otlp =>
            {
                otlp.Endpoint = new Uri(metricsEndpoint);
                otlp.Protocol = OtlpExportProtocol.HttpProtobuf;
            }));
}

if (tracesEndpoint is not null)
{
    builder.Services.AddOpenTelemetry()
        .ConfigureResource(resource => resource.AddService("measurement-consumer"))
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

builder.Build().Run();
