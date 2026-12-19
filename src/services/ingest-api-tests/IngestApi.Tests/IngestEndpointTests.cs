using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using IngestApi.Features;

namespace IngestApi.Tests;

public class IngestEndpointTests
{
    private static Measurement ValidMeasurement() => new(
        VehicleId: "veh-00042",
        Lat: 41.015137,
        Lon: 28.979530,
        Speed: 87.5,
        MeasurementTime: DateTimeOffset.Parse("2026-12-08T10:00:00Z"));

    private static StringContent Json(string body) =>
        new(body, Encoding.UTF8, "application/json");

    [Fact]
    public async Task Post_ValidMeasurement_Returns202()
    {
        using var factory = new IngestAppFactory();

        var response = await factory.CreateClient().PostAsJsonAsync("/api/ingest", ValidMeasurement());

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
    }

    [Fact]
    public async Task Post_ValidMeasurement_GoesToValidTopic()
    {
        using var factory = new IngestAppFactory();

        await factory.CreateClient().PostAsJsonAsync("/api/ingest", ValidMeasurement());

        var (topic, message) = Assert.Single(factory.Published);
        Assert.Equal("vehicle-measurements", topic);
        Assert.Equal("veh-00042", message.Key);
        Assert.Contains("\"vehicleId\"", message.Value);
    }

    // The stamp has to come from the middleware's arrival time, not from the device's own
    // measurement time, which here is a fixed date in the past.
    [Fact]
    public async Task Post_ValidMeasurement_StampsRecordWithArrivalTime()
    {
        using var factory = new IngestAppFactory();
        var before = DateTimeOffset.UtcNow;

        await factory.CreateClient().PostAsJsonAsync("/api/ingest", ValidMeasurement());

        var (_, message) = Assert.Single(factory.Published);
        var stamped = DateTimeOffset.FromUnixTimeMilliseconds(message.Timestamp.UnixTimestampMs);

        Assert.InRange(stamped, before.AddSeconds(-1), DateTimeOffset.UtcNow.AddSeconds(1));
    }

    // The header is the only thing that keeps one request in one trace across the broker:
    // Confluent.Kafka writes nothing of its own, so losing this silently splits the pipeline
    // into disconnected traces.
    [Fact]
    public async Task Post_ValidMeasurement_CarriesTraceContextInHeaders()
    {
        // No listener means no activity, and then there is nothing to inject.
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == KafkaTracing.SourceName,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) =>
                ActivitySamplingResult.AllDataAndRecorded
        };
        ActivitySource.AddActivityListener(listener);

        using var factory = new IngestAppFactory();

        await factory.CreateClient().PostAsJsonAsync("/api/ingest", ValidMeasurement());

        var (_, message) = Assert.Single(factory.Published);
        var traceparent = IngestAppFactory.HeaderValue(message, "traceparent");

        Assert.NotNull(traceparent);
        Assert.True(ActivityContext.TryParse(traceparent, null, out var context));
        Assert.NotEqual(default, context.TraceId);
    }

    [Fact]
    public async Task Post_InvalidMeasurement_Returns400WithFieldNames()
    {
        using var factory = new IngestAppFactory();
        var measurement = ValidMeasurement() with { Lat = 95, Speed = -3 };

        var response = await factory.CreateClient().PostAsJsonAsync("/api/ingest", measurement);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Lat", body);
        Assert.Contains("Speed", body);
    }

    [Fact]
    public async Task Post_InvalidMeasurement_GoesToInvalidTopic()
    {
        using var factory = new IngestAppFactory();
        var measurement = ValidMeasurement() with { Lat = 95, Speed = -3 };

        await factory.CreateClient().PostAsJsonAsync("/api/ingest", measurement);

        var (topic, message) = Assert.Single(factory.Published);
        Assert.Equal("vehicle-measurements-invalid", topic);
        Assert.Equal("Lat,Speed", IngestAppFactory.HeaderValue(message, "validation-errors"));
    }

    [Fact]
    public async Task Post_EmptyJsonObject_Returns400()
    {
        using var factory = new IngestAppFactory();

        var response = await factory.CreateClient().PostAsync("/api/ingest", Json("{}"));
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Lat", body);
        Assert.Contains("Lon", body);
        Assert.Contains("Speed", body);
    }

    [Fact]
    public async Task Post_MalformedJson_DoesNotReachKafka()
    {
        using var factory = new IngestAppFactory();

        var response = await factory.CreateClient().PostAsync("/api/ingest", Json("{\"lat\":"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(factory.Published);
    }

    [Fact]
    public async Task Post_EmptyBody_Returns400NotServerError()
    {
        using var factory = new IngestAppFactory();

        var response = await factory.CreateClient().PostAsync("/api/ingest", Json(""));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
