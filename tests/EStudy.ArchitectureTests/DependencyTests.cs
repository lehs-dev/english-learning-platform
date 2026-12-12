using System.Xml.Linq;
namespace EStudy.ArchitectureTests;

public sealed class DependencyTests
{
    [Fact]
    public void ProjectDependenciesPointInward()
    {
        DirectoryInfo? dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "EStudy.slnx")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        var allowed = new Dictionary<string, string[]> { ["Domain"] = [], ["Application"] = ["Domain"], ["Infrastructure"] = ["Domain", "Application"], ["Api"] = ["Application", "Infrastructure"] };
        foreach (var (layer, references) in allowed)
        {
            var xml = XDocument.Load(Path.Combine(dir!.FullName, "src", $"EStudy.{layer}", $"EStudy.{layer}.csproj"));
            var actual = xml.Descendants("ProjectReference").Select(n => Path.GetFileNameWithoutExtension(n.Attribute("Include")!.Value)).OrderBy(x => x).ToArray();
            Assert.Equal(references.Select(x => "EStudy." + x).OrderBy(x => x).ToArray(), actual);
            if (layer is "Domain" or "Application")
            {
                Assert.Empty(xml.Descendants("PackageReference"));
                Assert.Empty(xml.Descendants("FrameworkReference"));
            }
        }
    }
}
