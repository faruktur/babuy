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

    [Fact]
    public void Validate_RejectsLatitudeOutOfRange()
    {
        var measurementMax = ValidMeasurement() with { Lat = 95 };
        var measurementMin = ValidMeasurement() with { Lat = -91 };
        var errorsMax = measurementMax.Validate();
        var errorsMin = measurementMin.Validate();

        Assert.Contains(nameof(Measurement.Lat), errorsMax);
        Assert.Contains(nameof(Measurement.Lat), errorsMin);
    }

    [Fact]
    public void Validate_RejectsLongitudeOutOfRange()
    {
        var measurementMax = ValidMeasurement() with { Lon = 182 };
        var measurementMin = ValidMeasurement() with { Lon = -182 };
        var errorsMax = measurementMax.Validate();
        var errorsMin = measurementMin.Validate();

        Assert.Contains(nameof(Measurement.Lon), errorsMax);
        Assert.Contains(nameof(Measurement.Lon), errorsMin);
    }

    [Fact]
    public void Validate_RejectsSpeedOutOfRange()
    {
        var measurementMax = ValidMeasurement() with { Speed = 203 };
        var measurementMin = ValidMeasurement() with { Speed = -1 };
        var errorsMax = measurementMax.Validate();
        var errorsMin = measurementMin.Validate();

        Assert.Contains(nameof(Measurement.Speed), errorsMax);
        Assert.Contains(nameof(Measurement.Speed), errorsMin);
    }


}
