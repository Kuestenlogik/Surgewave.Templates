using System.Reflection;
using System.Text.RegularExpressions;

namespace Kuestenlogik.Surgewave.Templates.Tests;

/// <summary>
/// A template names the versions of its packages itself, since a project made of it has no central list: the versions of
/// Surgewave are to be those the tests run the broker with.
/// </summary>
public sealed partial class TemplateVersionTests
{
    [Fact]
    public void TheTemplates_NameTheVersionOfSurgewave_TheyAreTestedWith()
    {
        var content = Path.Combine(Path.GetDirectoryName(typeof(TemplateVersionTests).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "TemplatesProject").Value!)!, "content");
        var tested = typeof(Runtime.SurgewaveRuntime).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('+')[0];

        var named = Directory.GetFiles(content, "*.csproj", SearchOption.AllDirectories)
            .SelectMany(file => SurgewavePackage().Matches(File.ReadAllText(file))
                .Select(m => $"{Path.GetFileName(file)}: {m.Groups[1].Value}"))
            .ToList();

        Assert.NotEmpty(named);
        Assert.All(named, n => Assert.EndsWith($": {tested}", n, StringComparison.Ordinal));
    }

    [GeneratedRegex("""Include="Kuestenlogik\.Surgewave\.[^"]+" Version="([^"]+)" """)]
    private static partial Regex SurgewavePackage();
}
