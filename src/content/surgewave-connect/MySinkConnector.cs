using Kuestenlogik.Surgewave.Connect;
using Kuestenlogik.Surgewave.Plugins.Configuration;

namespace MyConnectorPlugin;

/// <summary>
/// Reads from topics and writes to an external system.
/// </summary>
[ConnectorMetadata(
    Name = "my-connector",
    Description = "A custom connector",
    Author = "Your Name",
    Tags = "custom")]
public sealed class MySinkConnector : SinkConnector
{
    private Dictionary<string, string> _config = [];

    public override string Version => "1.0.0";

    public override Type TaskClass => typeof(MySinkTask);

    public override ConfigDef Config => new ConfigDef()
        .Define("connection.url", ConfigType.String, "http://localhost:8080", Importance.High, "Address of the external system")
        .Define("topics", ConfigType.String, Importance.High, "Topics to read from, separated by commas");

    public override void Start(IDictionary<string, string> config)
        => _config = new Dictionary<string, string>(config);

    public override void Stop() => _config.Clear();

    public override IReadOnlyList<IDictionary<string, string>> TaskConfigs(int maxTasks)
    {
        // The partitions of the topics are shared out among the tasks.
        return [.. Enumerable.Range(0, maxTasks).Select(_ => new Dictionary<string, string>(_config))];
    }
}
