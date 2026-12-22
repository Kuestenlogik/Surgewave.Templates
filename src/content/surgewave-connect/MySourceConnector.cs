using Kuestenlogik.Surgewave.Connect;
using Kuestenlogik.Surgewave.Plugins.Configuration;

namespace MyConnectorPlugin;

/// <summary>
/// Reads from an external system and writes to a topic.
/// </summary>
[ConnectorMetadata(
    Name = "my-connector",
    Description = "A custom connector",
    Author = "Your Name",
    Tags = "custom")]
public sealed class MySourceConnector : SourceConnector
{
    private Dictionary<string, string> _config = [];

    public override string Version => "1.0.0";

    public override Type TaskClass => typeof(MySourceTask);

    public override ConfigDef Config => new ConfigDef()
        .Define("connection.url", ConfigType.String, "http://localhost:8080", Importance.High, "Address of the external system")
        .Define("topic", ConfigType.String, Importance.High, "Topic to write to")
        .Define("poll.interval.ms", ConfigType.Int, 1000, Importance.Medium, "Time between two polls in milliseconds");

    public override void Start(IDictionary<string, string> config)
        => _config = new Dictionary<string, string>(config);

    public override void Stop() => _config.Clear();

    public override IReadOnlyList<IDictionary<string, string>> TaskConfigs(int maxTasks)
    {
        // One task: two would read the same data twice. Give each task its own part of the source to run more.
        return [new Dictionary<string, string>(_config)];
    }
}
