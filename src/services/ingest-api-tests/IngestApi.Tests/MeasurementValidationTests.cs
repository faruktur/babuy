using IngestApi.Features;

namespace IngestApi.Tests;

public class MeasurementValidationTests
{
    private static Measurement ValidMeasurement() => new(
        VehicleId: "veh-00042",
        Lat: 41.015137,
        Lon: 28.979530,
        Speed: 87.5,
        MeasurementTime: DateTimeOffset.UtcNow);

    [Theory]
    [InlineData(-90.0)]
    [InlineData(90.0)]
    public void Validate_AcceptsLatitudeAtBounds(double lat)
    {
        var errors = (ValidMeasurement() with { Lat = lat }).Validate();

        Assert.DoesNotContain(nameof(Measurement.Lat), errors);
    }

    [Theory]
    [InlineData(-90.0001)]
    [InlineData(90.0001)]
    [InlineData(null)]
    public void Validate_RejectsMissingOrOutOfRangeLatitude(double? lat)
    {
        var errors = (ValidMeasurement() with { Lat = lat }).Validate();

        Assert.Contains(nameof(Measurement.Lat), errors);
    }

    [Theory]
    [InlineData(-180.0)]
    [InlineData(180.0)]
    public void Validate_AcceptsLongitudeAtBounds(double lon)
    {
        var errors = (ValidMeasurement() with { Lon = lon }).Validate();

        Assert.DoesNotContain(nameof(Measurement.Lon), errors);
    }

    [Theory]
    [InlineData(-180.0001)]
    [InlineData(180.0001)]
    [InlineData(null)]
    public void Validate_RejectsMissingOrOutOfRangeLongitude(double? lon)
    {
        var errors = (ValidMeasurement() with { Lon = lon }).Validate();

        Assert.Contains(nameof(Measurement.Lon), errors);
    }

    [Theory]
    [InlineData(0.0)]   // a parked vehicle is valid
    [InlineData(200.0)]
    public void Validate_AcceptsSpeedAtBounds(double speed)
    {
        var errors = (ValidMeasurement() with { Speed = speed }).Validate();

        Assert.DoesNotContain(nameof(Measurement.Speed), errors);
    }

    [Theory]
    [InlineData(-0.0001)]
    [InlineData(200.0001)]
    [InlineData(null)]
    public void Validate_RejectsMissingOrOutOfRangeSpeed(double? speed)
    {
        var errors = (ValidMeasurement() with { Speed = speed }).Validate();

        Assert.Contains(nameof(Measurement.Speed), errors);
    }

    [Fact]
    public void Validate_AcceptsValidMeasurement()
    {
        var errors = ValidMeasurement().Validate();

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_ReturnsEveryInvalidField()
    {
        var measurement = ValidMeasurement() with { Lat = 95, Speed = -3 };

        var errors = measurement.Validate().ToArray();

        Assert.Contains(nameof(Measurement.Lat), errors);
        Assert.Contains(nameof(Measurement.Speed), errors);
        Assert.Equal(2, errors.Length);
    }
}
