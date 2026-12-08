namespace IngestApi.Features;

public record Measurement(
    string? VehicleId,
    double? Lat,
    double? Lon,
    double? Speed,
    DateTimeOffset? MeasurementTime
)
{
    // Returns the names of the invalid fields; empty means valid.
    public IEnumerable<string> Validate()
    {
        var errors = new List<string>();

        // Both are primary key columns in the measurements table, so neither may be missing.
        if (string.IsNullOrWhiteSpace(VehicleId)) errors.Add(nameof(VehicleId));

        if (MeasurementTime is null) errors.Add(nameof(MeasurementTime));

        if (Lat is null or < -90 or > 90) errors.Add(nameof(Lat));

        if (Lon is null or < -180 or > 180) errors.Add(nameof(Lon));

        if (Speed is null or < 0 or > 200) errors.Add(nameof(Speed));

        return errors;
    }
}
