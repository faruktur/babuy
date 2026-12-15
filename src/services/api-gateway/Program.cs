var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();

// Routes live in appsettings.json: a route change is a config change, not a rebuild.
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

var app = builder.Build();

// Liveness: process is up. Readiness: ready to take traffic.
// Both are static for now, as on the other services.
app.MapHealthChecks("/health/live");
app.MapHealthChecks("/health/ready");

app.MapReverseProxy();

app.Run();
