using System.Xml.Linq;

namespace AqLife.CoreTest.UnitTest.Architecture;

/// <summary>
/// Guards the modular-monolith project dependency graph.
/// These checks inspect project references (not only compiled assembly references),
/// so even an unused cross-module ProjectReference is rejected.
/// </summary>
public sealed class ModuleBoundaryTests
{
    private static readonly string[] ModuleNames =
    [
        "Account",
        "Category",
        "Corpus",
        "Favorite",
        "File",
        "Plan",
        "Share",
        "Tag"
    ];

    private static readonly HashSet<string> ModuleFoundationReferences =
    [
        "Abstractions",
        "Core",
        "Domain",
        "Shared"
    ];

    private static readonly HashSet<string> InfrastructureReferences =
    [
        "Abstractions",
        "Domain",
        "Shared"
    ];

    private static readonly string ArchitectureDirectory =
        Path.Combine(AppContext.BaseDirectory, "Architecture");

    [Fact]
    public void BusinessModules_MustNotReferenceOtherBusinessModules()
    {
        var moduleProjects = GetModuleProjects();

        Assert.True(
            ModuleNames.ToHashSet(StringComparer.Ordinal).SetEquals(moduleProjects.Keys),
            $"Expected module projects [{string.Join(", ", ModuleNames)}], " +
            $"but found [{string.Join(", ", moduleProjects.Keys)}].");

        foreach (var (moduleName, projectPath) in moduleProjects)
        {
            var references = ReadProjectReferences(projectPath);
            var forbiddenReferences = references
                .Where(reference => ModuleNames.Contains(reference, StringComparer.Ordinal))
                .ToArray();

            Assert.True(
                forbiddenReferences.Length == 0,
                $"Module '{moduleName}' must not reference other business modules. " +
                $"Found: {string.Join(", ", forbiddenReferences)}.");
        }
    }

    [Fact]
    public void BusinessModules_MayReferenceOnlySharedFoundationProjects()
    {
        foreach (var (moduleName, projectPath) in GetModuleProjects())
        {
            var unexpectedReferences = ReadProjectReferences(projectPath)
                .Where(reference => !ModuleFoundationReferences.Contains(reference))
                .ToArray();

            Assert.True(
                unexpectedReferences.Length == 0,
                $"Module '{moduleName}' has references outside the allowed foundation: " +
                $"{string.Join(", ", unexpectedReferences)}.");
        }
    }

    [Fact]
    public void Infrastructure_MustNotReferenceApplicationOrBusinessModules()
    {
        var references = ReadProjectReferences(
            Path.Combine(ArchitectureDirectory, "Infrastructure.csproj"));

        var unexpectedReferences = references
            .Where(reference => !InfrastructureReferences.Contains(reference))
            .ToArray();

        Assert.True(
            unexpectedReferences.Length == 0,
            "Infrastructure may reference only Abstractions, Domain and Shared. " +
            $"Found: {string.Join(", ", unexpectedReferences)}.");
    }

    [Fact]
    public void ApplicationCompositionRoot_MustReferenceEveryBusinessModule()
    {
        var references = ReadProjectReferences(
            Path.Combine(ArchitectureDirectory, "Application.csproj"));

        var missingModules = ModuleNames
            .Where(moduleName => !references.Contains(moduleName, StringComparer.Ordinal))
            .ToArray();

        Assert.True(
            missingModules.Length == 0,
            "The Application composition root must reference every business module. " +
            $"Missing: {string.Join(", ", missingModules)}.");
    }

    private static Dictionary<string, string> GetModuleProjects()
    {
        var modulesDirectory = Path.Combine(ArchitectureDirectory, "Modules");

        return Directory
            .GetFiles(modulesDirectory, "*.csproj", SearchOption.AllDirectories)
            .ToDictionary(
                path => Path.GetFileNameWithoutExtension(path),
                path => path,
                StringComparer.Ordinal);
    }

    private static string[] ReadProjectReferences(string projectPath)
    {
        var document = XDocument.Load(projectPath);

        return document
            .Descendants("ProjectReference")
            .Select(element => (string?)element.Attribute("Include"))
            .Where(include => !string.IsNullOrWhiteSpace(include))
            .Select(include => Path.GetFileNameWithoutExtension(
                include!.Replace('\\', '/').Split('/').Last()))
            .ToArray();
    }
}
