using Kuestenlogik.Surgewave.Client;
using Kuestenlogik.Surgewave.Client.Consumer;
using SurgewaveWorkerApp;

var builder = Host.CreateApplicationBuilder(args);

// Register Surgewave consumer as singleton
builder.Services.AddSingleton(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var bootstrapServers = config["Surgewave:BootstrapServers"] ?? "localhost:9092";
    var groupId = config["Surgewave:GroupId"] ?? "my-worker-group";

    // Connects with the first call that needs the broker, so the host starts without one
    return new SurgewaveConsumer<string, string>(options =>
    {
        options.BootstrapServers = bootstrapServers;
        options.GroupId = groupId;
        // Where a group without a committed offset begins: with what the topic already holds
        options.AutoOffsetReset = AutoOffsetReset.Earliest;
    });
});

// Register the worker
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
