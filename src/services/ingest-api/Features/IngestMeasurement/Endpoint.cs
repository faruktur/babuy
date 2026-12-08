namespace IngestApi.Features;

public static class IngestEndpoints
{
    public static void MapIngestEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/ingest").WithTags("Ingestion");
        group.MapPost("/", Ingest);
    }

    // shortcut: a malformed JSON body fails model binding and never reaches the invalid
    // topic; revisit when validation is taken up properly.
    private static async Task<IResult> Ingest(
        Measurement measurement,
        MeasurementPublisher publisher,
        CancellationToken ct)
    {

        var errors = measurement.Validate().ToArray();

        if (errors.Length > 0)
        {
            await publisher.PublishInvalidAsync(measurement, errors, ct);
            return Results.BadRequest(new { errors });
        }

        await publisher.PublishValidAsync(measurement, ct);
        return Results.Accepted();
    }
}
