using Confluent.Kafka;
using IngestApi.Features;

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

var app = builder.Build();

// Liveness: process is up. Readiness: ready to take traffic.
// Both are static for now; a Kafka connectivity probe belongs to readiness.
app.MapHealthChecks("/health/live");
app.MapHealthChecks("/health/ready");

app.MapIngestEndpoints();

app.Run();

// WebApplicationFactory needs a public Program; top-level statements make it internal.
public partial class Program;
