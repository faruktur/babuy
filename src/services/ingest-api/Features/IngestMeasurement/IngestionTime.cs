namespace IngestApi.Features;

// The moment a request arrived, stamped before model binding and validation so that the
// measured window starts where the caller's wait starts, not where the Kafka produce call
// happens. Carried on the request, read by the endpoint, written to the Kafka record.
public static class IngestionTime
{
    private const string Key = "ingestion-time";

    public static IApplicationBuilder UseIngestionTime(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            context.Items[Key] = DateTimeOffset.UtcNow;
            await next(context);
        });

    // Throws when the middleware is not registered. A fallback to "now" would silently report
    // a delay of zero, which reads as a healthy system instead of a missing stamp.
    public static DateTimeOffset Of(HttpContext context) => (DateTimeOffset)context.Items[Key]!;
}
