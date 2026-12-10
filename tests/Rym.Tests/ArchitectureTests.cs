namespace Rym.Tests;

public class ArchitectureTests
{
    private static readonly string[] ExcludedDirectories = [".git", "bin", "obj", "artifacts", "node_modules", "dist"];

    [Fact]
    public void ProgramDoesNotContainEndpointHandlersOrHttpContracts()
    {
        var root = FindRepositoryRoot();
        var program = File.ReadAllText(Path.Combine(root, "src", "Rym.Server", "Program.cs"));
        var forbiddenSnippets = new[] { "MapGet(", "MapPost(", "MapPut(", "MapDelete(", "record " };

        var matches = forbiddenSnippets
            .Where(snippet => program.Contains(snippet, StringComparison.Ordinal))
            .ToArray();

        Assert.Empty(matches);
    }

    [Fact]
    public void OldGenericReportNamespacesAreNotUsed()
    {
        var root = FindRepositoryRoot();
        var files = CSharpFiles(root);
        var forbiddenSnippets = new[] { "Rym.Server." + "Models", "Rym.Server." + "Services" };

        var matches = files
            .SelectMany(file => forbiddenSnippets
                .Where(snippet => File.ReadAllText(file).Contains(snippet, StringComparison.Ordinal))
                .Select(snippet => $"{Path.GetRelativePath(root, file)} contiene {snippet}"))
            .ToArray();

        Assert.Empty(matches);
    }

    [Fact]
    public void FeatureContractsDoNotDependOnInfrastructureOrAspNet()
    {
        var root = FindRepositoryRoot();
        var contractsRoot = Path.Combine(root, "src", "Rym.Server", "Features");
        var contractFiles = Directory
            .EnumerateFiles(contractsRoot, "*.cs", SearchOption.AllDirectories)
            .Where(file => Path.GetRelativePath(contractsRoot, file).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Contains("Contracts"));
        var forbiddenSnippets = new[]
        {
            "Microsoft.AspNetCore",
            "Microsoft.EntityFrameworkCore",
            "Microsoft.AspNetCore.Identity",
            "Rym.Server.Data",
            "Rym.Server.Infrastructure"
        };

        var matches = contractFiles
            .SelectMany(file => forbiddenSnippets
                .Where(snippet => File.ReadAllText(file).Contains(snippet, StringComparison.Ordinal))
                .Select(snippet => $"{Path.GetRelativePath(root, file)} contiene {snippet}"))
            .ToArray();

        Assert.Empty(matches);
    }

    [Fact]
    public void ReportsFeatureDoesNotDependOnAuthOrSecurityFeatures()
    {
        var root = FindRepositoryRoot();
        var reportsRoot = Path.Combine(root, "src", "Rym.Server", "Features", "Reports");
        var files = Directory.EnumerateFiles(reportsRoot, "*.cs", SearchOption.AllDirectories);
        var forbiddenSnippets = new[] { "Rym.Server.Features.Auth", "Rym.Server.Features.Security" };

        var matches = files
            .SelectMany(file => forbiddenSnippets
                .Where(snippet => File.ReadAllText(file).Contains(snippet, StringComparison.Ordinal))
                .Select(snippet => $"{Path.GetRelativePath(root, file)} contiene {snippet}"))
            .ToArray();

        Assert.Empty(matches);
    }

    private static IEnumerable<string> CSharpFiles(string root) =>
        Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Where(file => !IsInExcludedDirectory(root, file));

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Rym.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("No se encontro la raiz del repositorio.");
    }

    private static bool IsInExcludedDirectory(string root, string file)
    {
        var relative = Path.GetRelativePath(root, file);
        var parts = relative.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return parts.Any(part => ExcludedDirectories.Contains(part, StringComparer.OrdinalIgnoreCase));
    }
}
