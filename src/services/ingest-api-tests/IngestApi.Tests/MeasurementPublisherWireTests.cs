using System.Text;
using System.Text.Json;
using Confluent.Kafka;
using IngestApi.Features;

namespace IngestApi.Tests;

// What no mock can show: the broker accepts the message and the bytes on the topic are
// the ones the Java consumer will have to read.
[Trait("Category", "Integration")]
public class MeasurementPublisherWireTests(KafkaFixture kafka) : IClassFixture<KafkaFixture>
{
    private const string ValidTopic = "vehicle-measurements";
    private const string InvalidTopic = "vehicle-measurements-invalid";

    private static Measurement Measurement(string vehicleId) => new(
        VehicleId: vehicleId,
        Lat: 41.015137,
        Lon: 28.979530,
        Speed: 87.5,
        MeasurementTime: DateTimeOffset.Parse("2026-12-08T10:00:00Z"));

    private IProducer<string, string> CreateProducer() =>
        new ProducerBuilder<string, string>(new ProducerConfig
        {
            BootstrapServers = kafka.BootstrapServers,
            EnableIdempotence = true
        }).Build();

    // Tests share the topics, so each one looks for its own vehicle id.
    private Message<string, string> ConsumeByKey(string topic, string key)
    {
        using var consumer = new ConsumerBuilder<string, string>(new ConsumerConfig
        {
            BootstrapServers = kafka.BootstrapServers,
            GroupId = Guid.NewGuid().ToString(),
            AutoOffsetReset = AutoOffsetReset.Earliest
        }).Build();

        consumer.Subscribe(topic);

        var deadline = DateTime.UtcNow.AddSeconds(30);
        while (DateTime.UtcNow < deadline)
        {
            var result = consumer.Consume(TimeSpan.FromSeconds(5));
            if (result?.Message?.Key == key) return result.Message;
        }

        throw new TimeoutException($"No message with key '{key}' on '{topic}'.");
    }

    [Fact]
    public async Task PublishValidAsync_MessageArrivesOnValidTopic()
    {
        using var producer = CreateProducer();
        var publisher = new MeasurementPublisher(producer);

        await publisher.PublishValidAsync(Measurement("veh-arrives"), DateTimeOffset.UtcNow, CancellationToken.None);

        var message = ConsumeByKey(ValidTopic, "veh-arrives");
        Assert.NotNull(message.Value);
    }

    [Fact]
    public async Task PublishValidAsync_WritesWireContract()
    {
        using var producer = CreateProducer();
        var publisher = new MeasurementPublisher(producer);

        await publisher.PublishValidAsync(Measurement("veh-contract"), DateTimeOffset.UtcNow, CancellationToken.None);

        var message = ConsumeByKey(ValidTopic, "veh-contract");
        var json = JsonDocument.Parse(message.Value).RootElement;

        Assert.Equal("veh-contract", json.GetProperty("vehicleId").GetString());
        Assert.Equal(41.015137, json.GetProperty("lat").GetDouble());
        Assert.Equal(28.979530, json.GetProperty("lon").GetDouble());
        Assert.Equal(87.5, json.GetProperty("speed").GetDouble());
        Assert.True(json.TryGetProperty("measurementTime", out _));
    }

    [Fact]
    public async Task PublishInvalidAsync_WritesErrorsHeader()
    {
        using var producer = CreateProducer();
        var publisher = new MeasurementPublisher(producer);

        await publisher.PublishInvalidAsync(
            Measurement("veh-invalid"), ["Lat", "Speed"], DateTimeOffset.UtcNow, CancellationToken.None);

        var message = ConsumeByKey(InvalidTopic, "veh-invalid");

        Assert.True(message.Headers.TryGetLastBytes("validation-errors", out var bytes));
        Assert.Equal("Lat,Speed", Encoding.UTF8.GetString(bytes));
    }

    [Fact]
    public async Task PublishValidAsync_KeepsTimestampOffsetAsSent()
    {
        using var producer = CreateProducer();
        var publisher = new MeasurementPublisher(producer);
        var measurement = Measurement("veh-offset") with
        {
            MeasurementTime = DateTimeOffset.Parse("2026-12-08T13:00:00+03:00")
        };

        await publisher.PublishValidAsync(measurement, DateTimeOffset.UtcNow, CancellationToken.None);

        var message = ConsumeByKey(ValidTopic, "veh-offset");

        Assert.Contains("+03:00", message.Value);
    }

    // What no mock can show: the broker leaves the producer's stamp alone. It only does so
    // while the topic keeps message.timestamp.type at CreateTime -- LogAppendTime would
    // overwrite it with the broker's clock and the live path latency would be measured from
    // the wrong moment.
    [Fact]
    public async Task PublishValidAsync_BrokerKeepsIngestionTimeOnTheRecord()
    {
        using var producer = CreateProducer();
        var publisher = new MeasurementPublisher(producer);
        var ingestionTime = DateTimeOffset.UtcNow;

        await publisher.PublishValidAsync(Measurement("veh-stamp"), ingestionTime, CancellationToken.None);

        var message = ConsumeByKey(ValidTopic, "veh-stamp");

        Assert.Equal(TimestampType.CreateTime, message.Timestamp.Type);
        Assert.Equal(ingestionTime.ToUnixTimeMilliseconds(), message.Timestamp.UnixTimestampMs);
    }
}
