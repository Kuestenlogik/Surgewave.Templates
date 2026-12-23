using Kuestenlogik.Surgewave.Streams;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

// Load configuration
var config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false)
    .AddEnvironmentVariables()
    .Build();

var bootstrapServers = config["Surgewave:BootstrapServers"] ?? "localhost:9092";
var inputTopic = config["Surgewave:InputTopic"] ?? "input-topic";
var outputTopic = config["Surgewave:OutputTopic"] ?? "output-topic";
var applicationId = config["Surgewave:ApplicationId"] ?? "surgewave-streams-app";

Console.WriteLine($"Starting Surgewave Streams application: {applicationId}");
Console.WriteLine($"Input topic: {inputTopic}");
Console.WriteLine($"Output topic: {outputTopic}");
Console.WriteLine("Press Ctrl+C to stop.");
Console.WriteLine();

// Setup cancellation
using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
    Console.WriteLine("\nShutting down...");
};

// Build stream topology
var builder = new StreamsBuilder();

// Example: Read from input, transform, write to output
// Keys and values are plain text; without a serde named here they are read as JSON
var text = Serdes.String();
var stream = builder.Stream(inputTopic, Consumed<string, string>.With(text, text));

// Transform: Convert to uppercase
var transformed = stream
    .MapValues(value => value.ToUpperInvariant())
    .Peek((key, value) => Console.WriteLine($"Processing: {key} -> {value}"));

// Write to output topic, as plain text again; without the serdes the mapped value would be written as JSON
transformed.To(outputTopic, Produced<string, string>.With(text, text));

// Build and start the streams application
var topology = builder.Build();

Console.WriteLine("Topology:");
Console.WriteLine(topology.Describe());
Console.WriteLine();

using var loggerFactory = LoggerFactory.Create(logging => logging.AddConsole());

await using (var streams = new StreamsApplication(
    new StreamsConfig
    {
        ApplicationId = applicationId,
        BootstrapServers = bootstrapServers
    },
    topology,
    loggerFactory))
{
    streams.Start();

    // Wait for cancellation
    await Task.Delay(Timeout.Infinite, cts.Token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
}

Console.WriteLine("Streams application stopped.");
