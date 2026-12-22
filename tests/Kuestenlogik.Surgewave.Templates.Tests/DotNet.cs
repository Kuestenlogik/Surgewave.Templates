using System.Collections.Concurrent;
using System.Diagnostics;

namespace Kuestenlogik.Surgewave.Templates.Tests;

/// <summary>Runs <c>dotnet</c>: to its end, or as an application that goes on until it is disposed.</summary>
internal sealed class DotNet : IAsyncDisposable
{
    private readonly Process _process;
    private readonly ConcurrentQueue<string> _output = new();

    private DotNet(string directory, IReadOnlyDictionary<string, string> environment, IReadOnlyList<string> arguments)
    {
        var start = new ProcessStartInfo("dotnet", arguments)
        {
            WorkingDirectory = directory,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        // The build servers would outlive the test and hold its output open
        start.Environment["MSBUILDDISABLENODEREUSE"] = "1";
        start.Environment["UseSharedCompilation"] = "false";
        foreach (var (name, value) in environment)
            start.Environment[name] = value;

        _process = new Process { StartInfo = start };
        _process.OutputDataReceived += (_, e) => Add(e.Data);
        _process.ErrorDataReceived += (_, e) => Add(e.Data);
        _process.Start();
        _process.BeginOutputReadLine();
        _process.BeginErrorReadLine();
    }

    public string Output => string.Join(Environment.NewLine, _output);

    public static async Task RunAsync(string directory, params string[] arguments)
    {
        await using var run = new DotNet(directory, new Dictionary<string, string>(), arguments);
        await run.WaitForExitAsync();
    }

    public static DotNet Start(TemplateProject project, params (string Name, string Value)[] settings)
        => new(project.Directory, settings.ToDictionary(s => s.Name, s => s.Value), [project.Assembly]);

    public async Task WriteLineAsync(string line)
    {
        await _process.StandardInput.WriteLineAsync(line);
        await _process.StandardInput.FlushAsync();
    }

    public async Task WaitForExitAsync()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        await _process.WaitForExitAsync(timeout.Token);
        Assert.True(_process.ExitCode == 0, $"Exit code {_process.ExitCode}:{Environment.NewLine}{Output}");
    }

    public async Task WaitForOutputAsync(string text)
    {
        var deadline = Stopwatch.StartNew();
        while (!Output.Contains(text, StringComparison.Ordinal))
        {
            Assert.False(_process.HasExited, $"Ended with {(_process.HasExited ? _process.ExitCode : 0)}:{Environment.NewLine}{Output}");
            Assert.True(deadline.Elapsed < TimeSpan.FromMinutes(1), $"'{text}' was not written:{Environment.NewLine}{Output}");
            await Task.Delay(50, TestContext.Current.CancellationToken);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (!_process.HasExited)
        {
            _process.Kill(entireProcessTree: true);
            await _process.WaitForExitAsync();
        }

        _process.Dispose();
    }

    private void Add(string? line)
    {
        if (line is not null)
            _output.Enqueue(line);
    }
}
