var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();

var app = builder.Build();

// Liveness: process is up. Readiness: ready to take traffic.
// Both are static for now; a Kafka connectivity probe belongs to readiness
// once the producer exists.
app.MapHealthChecks("/health/live");
app.MapHealthChecks("/health/ready");

app.Run();
