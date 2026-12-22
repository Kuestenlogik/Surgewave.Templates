# Surgewave.Templates

`dotnet new` templates for quickly scaffolding Surgewave applications.

## What This Adds to Surgewave

Surgewave.Templates provides project templates so you can bootstrap new Surgewave applications in seconds with `dotnet new`. Instead of manually wiring up producers, consumers, stream processors, or connectors, pick a template and start writing business logic immediately.

## Installation

```bash
# From NuGet (when published)
dotnet new install Kuestenlogik.Surgewave.Templates

# From local package
dotnet new install ./artifacts/packages/Kuestenlogik.Surgewave.Templates.0.1.1-dev.nupkg
```

## Available Templates

| Template | Short Name | Description |
|----------|------------|-------------|
| Surgewave Producer | `surgewave-producer` | Console app that sends messages |
| Surgewave Consumer | `surgewave-consumer` | Console app that receives messages |
| Surgewave Worker | `surgewave-worker` | Background service with IHostedService |
| Surgewave ASP.NET | `surgewave-aspnet` | Web app with producer/consumer |
| Surgewave Streams | `surgewave-streams` | Stream processing application |
| Surgewave Connector | `surgewave-connect` | Custom connector plugin |

## Usage

### Create a Producer

```bash
dotnet new surgewave-producer -n MyProducer
cd MyProducer
dotnet run
```

### Create a Consumer

```bash
dotnet new surgewave-consumer -n MyConsumer --topic my-topic --groupId my-group
cd MyConsumer
dotnet run
```

### Create a Worker Service

```bash
dotnet new surgewave-worker -n MyWorker
cd MyWorker
dotnet run
```

### Create an ASP.NET Web App

```bash
dotnet new surgewave-aspnet -n MyWebApp
cd MyWebApp
dotnet run
# Visit http://localhost:5000
```

### Create a Streams Application

```bash
dotnet new surgewave-streams -n MyStreamsApp --inputTopic input --outputTopic output
cd MyStreamsApp
dotnet run
```

### Create a Custom Connector

```bash
# Source connector
dotnet new surgewave-connect -n MySourceConnector --connectorType source

# Sink connector
dotnet new surgewave-connect -n MySinkConnector --connectorType sink
```

## Template Parameters

### Common Parameters

| Parameter | Default | Description |
|-----------|---------|-------------|
| `--bootstrapServers` | `localhost:9092` | Surgewave/Kafka broker address |
| `--topic` | `my-topic` | Default topic name |

### Consumer/Worker Parameters

| Parameter | Default | Description |
|-----------|---------|-------------|
| `--groupId` | `my-consumer-group` | Consumer group ID |

### Streams Parameters

| Parameter | Default | Description |
|-----------|---------|-------------|
| `--inputTopic` | `input-topic` | Input topic |
| `--outputTopic` | `output-topic` | Output topic |

### Connector Parameters

| Parameter | Default | Description |
|-----------|---------|-------------|
| `--connectorType` | `source` | `source` or `sink` |

## Configuration

The applications use `appsettings.json` for configuration:

```json
{
  "Surgewave": {
    "BootstrapServers": "localhost:9092",
    "Topic": "my-topic",
    "GroupId": "my-consumer-group"
  }
}
```

Environment variables override the file, for example `Surgewave__BootstrapServers=broker:9092`.

The connector template has no `appsettings.json`: a connector gets its settings from the Connect worker.

> Surgewave.Streams 0.7.3 reads and transforms but does not write to the output topic yet. A project made of
> `surgewave-streams` needs the release after it for that.

## Uninstall

```bash
dotnet new uninstall Kuestenlogik.Surgewave.Templates
```

## Development

```bash
dotnet pack src/Kuestenlogik.Surgewave.Templates.csproj -c Release   # the package, in artifacts/packages
dotnet test --solution Kuestenlogik.Surgewave.Templates.slnx         # installs it, instantiates, builds and runs every template
```

The tests start a broker in their own process. A template names its package versions itself, so after an update of
Surgewave change them in `src/content/*/*.csproj` and in `Directory.Packages.props`; a test holds the two together.

## License

Apache 2.0
