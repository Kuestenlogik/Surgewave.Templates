using System.Globalization;
using System.Text;
using Kuestenlogik.Surgewave.Connect;

namespace MyConnectorPlugin;

/// <summary>
/// Reads the data the connector writes to its topic.
/// </summary>
public sealed class MySourceTask : SourceTask
{
    private readonly Dictionary<string, object> _sourcePartition = [];
    private string _topic = "";
    private int _pollIntervalMs;
    private long _next;

    public override string Version => "1.0.0";

    public override void Start(IDictionary<string, string> config)
    {
        _topic = config["topic"];
        _pollIntervalMs = config.TryGetValue("poll.interval.ms", out var interval)
            ? int.Parse(interval, CultureInfo.InvariantCulture)
            : 1000;
        _sourcePartition["source"] = config.TryGetValue("connection.url", out var url) ? url : "http://localhost:8080";

        // Go on where the task stopped the last time
        if (Context.OffsetStorageReader?.Offset(_sourcePartition) is { } stored && stored.TryGetValue("next", out var next))
            _next = Convert.ToInt64(next.ToString(), CultureInfo.InvariantCulture);
    }

    public override async Task<IReadOnlyList<SourceRecord>> PollAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(_pollIntervalMs, cancellationToken);

        // TODO: Replace with reading from the external system
        var number = _next++;
        return
        [
            new SourceRecord
            {
                SourcePartition = _sourcePartition,
                SourceOffset = new Dictionary<string, object> { ["next"] = _next },
                Topic = _topic,
                Key = Encoding.UTF8.GetBytes($"key-{number}"),
                Value = Encoding.UTF8.GetBytes($"Sample data {number}")
            }
        ];
    }

    public override void Stop()
    {
        // TODO: Close the connection to the external system
    }
}
