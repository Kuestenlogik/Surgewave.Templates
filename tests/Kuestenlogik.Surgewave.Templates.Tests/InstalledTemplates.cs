using System.Reflection;

namespace Kuestenlogik.Surgewave.Templates.Tests;

/// <summary>
/// The templates as a user gets them: packed, installed from the package and instantiated with <c>dotnet new</c>. The
/// installation goes into a directory of its own and not into the one of the account that runs the tests.
/// </summary>
public sealed class InstalledTemplates : IAsyncLifetime
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("surgewave-templates-");
    private int _projects;

    private string Hive => Path.Combine(_root.FullName, "hive");

    public async ValueTask InitializeAsync()
    {
        var project = typeof(InstalledTemplates).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(a => a.Key == "TemplatesProject").Value!;
        var packages = Path.Combine(_root.FullName, "packages");
        await DotNet.RunAsync(_root.FullName, "pack", project, "-c", "Release", "-o", packages);
        await DotNet.RunAsync(_root.FullName, "new", "install", Directory.GetFiles(packages, "*.nupkg").Single(),
            "--debug:custom-hive", Hive);
    }

    /// <summary>Makes a project of the template and builds it, a warning being an error.</summary>
    public async Task<TemplateProject> BuildAsync(string template, params string[] parameters)
    {
        var name = $"Acme.Shop{Interlocked.Increment(ref _projects)}";
        var directory = Path.Combine(_root.FullName, name);
        await DotNet.RunAsync(_root.FullName,
            ["new", template, "-n", name, "-o", directory, "--debug:custom-hive", Hive, .. parameters]);
        var output = Path.Combine(directory, "out");
        await DotNet.RunAsync(directory, "build", "-c", "Release", "-o", output, "-warnaserror");
        return new TemplateProject(name, directory, Path.Combine(output, $"{name}.dll"));
    }

    public ValueTask DisposeAsync()
    {
        try
        {
            _root.Delete(recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Windows keeps the assembly of the connector test open until the process ends
        }

        return ValueTask.CompletedTask;
    }
}

/// <summary>A project made of a template, and the assembly it was built to.</summary>
public sealed record TemplateProject(string Name, string Directory, string Assembly);
