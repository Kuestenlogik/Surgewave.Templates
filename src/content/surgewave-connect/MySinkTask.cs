using System.Text;
using Kuestenlogik.Surgewave.Connect;

namespace MyConnectorPlugin;

/// <summary>
/// Writes the records of the topics to the external system.
/// </summary>
public sealed class MySinkTask : SinkTask
{
    public override string Version => "1.0.0";

    public override void Start(IDictionary<string, string> config)
    {
        // TODO: Open the connection to the external system
    }

    public override Task PutAsync(IReadOnlyList<SinkRecord> records, CancellationToken cancellationToken)
    {
        foreach (var record in records)
        {
            // TODO: Replace with writing to the external system
            var key = record.Key is null ? "" : Encoding.UTF8.GetString(record.Key);
            Console.WriteLine($"[{record.Topic}:{record.Partition}@{record.Offset}] {key}: {Encoding.UTF8.GetString(record.Value)}");
        }

        return Task.CompletedTask;
    }

    public override Task FlushAsync(IDictionary<TopicPartition, long> currentOffsets, CancellationToken cancellationToken)
    {
        // TODO: Return only once everything handed to PutAsync is stored: the offsets are committed afterwards
        return Task.CompletedTask;
    }

    public override void Stop()
    {
        // TODO: Close the connection to the external system
    }
}
