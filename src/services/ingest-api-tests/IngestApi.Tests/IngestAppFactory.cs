using System.Text;
using Confluent.Kafka;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;

namespace IngestApi.Tests;

// Runs the real app with the Kafka producer swapped out, so these tests need no broker.
internal sealed class IngestAppFactory : WebApplicationFactory<Program>
{
    private readonly IProducer<string, string> _producer = Substitute.For<IProducer<string, string>>();

    public List<(string Topic, Message<string, string> Message)> Published { get; } = [];

    public IngestAppFactory()
    {
        _producer
            .ProduceAsync(Arg.Any<string>(), Arg.Any<Message<string, string>>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                Published.Add(((string)call[0]!, (Message<string, string>)call[1]!));
                return Task.FromResult(new DeliveryResult<string, string>());
            });
    }

    public static string? HeaderValue(Message<string, string> message, string key) =>
        message.Headers?.TryGetLastBytes(key, out var bytes) == true
            ? Encoding.UTF8.GetString(bytes)
            : null;

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IProducer<string, string>>();
            services.AddSingleton(_producer);
        });
}
