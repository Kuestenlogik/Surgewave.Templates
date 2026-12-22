using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using Kuestenlogik.Surgewave.Client;
using Kuestenlogik.Surgewave.Client.Consumer;
using Kuestenlogik.Surgewave.Connect;
using Kuestenlogik.Surgewave.Runtime;
using Microsoft.Extensions.Logging.Abstractions;

namespace Kuestenlogik.Surgewave.Templates.Tests;

/// <summary>
/// Every template is instantiated, built and run against a broker: a template that no longer fits the packages it names
/// fails here and not at the user's.
/// </summary>
public sealed class TemplateTests(InstalledTemplates templates) : IClassFixture<InstalledTemplates>, IAsyncLifetime
{
    private SurgewaveRuntime _broker = null!;

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private (string, string) Broker => ("Surgewave__BootstrapServers", _broker.BootstrapServers);

    public async ValueTask InitializeAsync()
        => _broker = await SurgewaveRuntime.CreateBuilder().WithPort(0).WithMemoryStorage().WithAutoCreateTopics().Build().StartAsync();

    public ValueTask DisposeAsync() => _broker.DisposeAsync();

    [Fact]
    public async Task ProducerAndConsumer_ExchangeAMessage()
    {
        var producer = await templates.BuildAsync("surgewave-producer", "--topic", "orders");
        var consumer = await templates.BuildAsync("surgewave-consumer", "--topic", "orders", "--groupId", "billing");

        await using (var sending = DotNet.Start(producer, Broker))
        {
            await sending.WriteLineAsync("first order");
            await sending.WaitForOutputAsync("Sent to partition 0 at offset 0");
            await sending.WriteLineAsync("exit");
            await sending.WaitForExitAsync();
        }

        await using var reading = DotNet.Start(consumer, Broker);
        await reading.WaitForOutputAsync(": first order");
        Assert.Contains("Consumer group: billing", reading.Output, StringComparison.Ordinal);
        Assert.Contains("[orders:0@0]", reading.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Worker_ProcessesAMessage()
    {
        var project = await templates.BuildAsync("surgewave-worker", "--topic", "jobs");
        await ProduceAsync("jobs", "job-1", "clean up");

        await using var worker = DotNet.Start(project, Broker);

        await worker.WaitForOutputAsync("Processing message from jobs:0@0: job-1 = clean up");
    }

    [Fact]
    public async Task WebApplication_ProducesWhatIsPosted()
    {
        var project = await templates.BuildAsync("surgewave-aspnet", "--topic", "web");
        await using var web = DotNet.Start(project, Broker, ("ASPNETCORE_URLS", "http://127.0.0.1:0"));
        await web.WaitForOutputAsync("Application started");
        var address = web.Output.Split("Now listening on: ")[1].Split('\n')[0].Trim();
        using var http = new HttpClient { BaseAddress = new Uri(address) };

        using var response = await http.PostAsJsonAsync("/produce", new { key = "k", value = "posted" }, Stop);

        response.EnsureSuccessStatusCode();
        var sent = await response.Content.ReadFromJsonAsync<JsonElement>(Stop);
        Assert.Equal("web", sent.GetProperty("topic").GetString());
        Assert.Equal(("k", "posted"), await ConsumeAsync("web"));
        Assert.Equal("Healthy", await http.GetStringAsync("/health", Stop));
    }

    [Fact]
    public async Task Streams_TransformsWhatItReads()
    {
        var project = await templates.BuildAsync("surgewave-streams", "--inputTopic", "words", "--outputTopic", "loud");
        await ProduceAsync("words", "w", "quiet");

        await using var streams = DotNet.Start(project, Broker);

        // As far as Surgewave.Streams 0.7.3 goes: it reads and transforms, but writes nothing to the output topic. The
        // release after it does; the update to it is to read "loud" here.
        await streams.WaitForOutputAsync("Processing: w -> QUIET");
    }

    [Fact]
    public async Task SourceConnector_WritesToItsTopic_AndTheSinkConnectorReadsIt()
    {
        var source = await templates.BuildAsync("surgewave-connect", "--connectorType", "source");
        var sink = await templates.BuildAsync("surgewave-connect", "--connectorType", "sink");
        Assert.False(File.Exists(Path.Combine(source.Directory, "MySinkConnector.cs")));
        Assert.False(File.Exists(Path.Combine(sink.Directory, "MySourceConnector.cs")));
        await using var client = await SurgewaveClient.Create(_broker.BootstrapServers).BuildAsync(Stop);
        await using var worker = new ConnectWorker(
            new ConnectWorkerConfig { BootstrapServers = _broker.BootstrapServers, EnablePluginDiscovery = false },
            client, NullLogger<ConnectWorker>.Instance);
        worker.SetTypeResolver(name => new[] { source, sink }
            .Select(p => Assembly.LoadFrom(p.Assembly).GetType($"{p.Name}.{name}")).FirstOrDefault(t => t is not null));
        await worker.StartAsync(Stop);
        var console = Console.Out;
        await using var written = new StringWriter();
        Console.SetOut(TextWriter.Synchronized(written));
        try
        {
            await worker.CreateConnectorAsync("in", "MySourceConnector",
                new Dictionary<string, string> { ["topic"] = "samples", ["poll.interval.ms"] = "50" });
            Assert.Equal(("key-0", "Sample data 0"), await ConsumeAsync("samples"));
            await worker.CreateConnectorAsync("out", "MySinkConnector", new Dictionary<string, string> { ["topics"] = "samples" });

            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(1));
            while (!written.ToString().Contains(": Sample data ", StringComparison.Ordinal))
                await Task.Delay(50, timeout.Token);
        }
        finally
        {
            Console.SetOut(console);
        }

        Assert.Contains("[samples:0@", written.ToString(), StringComparison.Ordinal);
    }

    private async Task ProduceAsync(string topic, string key, string value)
    {
        await using var producer = new SurgewaveProducer<string, string>(o => o.BootstrapServers = _broker.BootstrapServers);
        await producer.ProduceAsync(topic, key, value, cancellationToken: Stop);
    }

    private async Task<(string? Key, string? Value)> ConsumeAsync(string topic)
    {
        await using var consumer = new SurgewaveConsumer<string, string>(o =>
        {
            o.BootstrapServers = _broker.BootstrapServers;
            o.GroupId = "test";
            o.AutoOffsetReset = AutoOffsetReset.Earliest;
        });
        consumer.Subscribe(topic);
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(1));
        while (true)
        {
            if (await consumer.ConsumeAsync(timeout.Token) is { } record)
                return (record.Key, record.Value);
        }
    }
}
