using System.Reflection;
using FluentAssertions;
using Lexora.Application.Interfaces;
using Lexora.Domain.Common;

namespace Lexora.Tests.Unit.Architecture;

public class CleanArchitectureBoundaryTests
{
    private static readonly Assembly DomainAssembly = typeof(AppError).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(IVocabularyService).Assembly;

    [Fact]
    public void Domain_ShouldNotReference_UiFrameworksOrEfCoreOrOuterLayers()
    {
        var referencedAssemblies = DomainAssembly.GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .ToList();

        referencedAssemblies.Should().NotContain(name =>
            name.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("Microsoft.Data.Sqlite", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("Microsoft.UI", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("Windows.UI", StringComparison.OrdinalIgnoreCase) ||
            name.Equals("Lexora.Application", StringComparison.OrdinalIgnoreCase) ||
            name.Equals("Lexora.Infrastructure", StringComparison.OrdinalIgnoreCase) ||
            name.Equals("Lexora.Presentation", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Application_ShouldReferenceOnlyDomain_AndNoEfCoreOrUiOrInfrastructure()
    {
        var referencedAssemblies = ApplicationAssembly.GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .ToList();

        referencedAssemblies.Should().Contain("Lexora.Domain");
        referencedAssemblies.Should().NotContain(name =>
            name.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("Microsoft.Data.Sqlite", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("Microsoft.UI", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("Windows.UI", StringComparison.OrdinalIgnoreCase) ||
            name.Equals("Lexora.Infrastructure", StringComparison.OrdinalIgnoreCase) ||
            name.Equals("Lexora.Presentation", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void PresentationViewsAndViewModels_ShouldNeverReferenceLexoraDbContextOrEfCore()
    {
        var repoRoot = FindRepoRoot();
        var presentationViewsAndVms = Directory.EnumerateFiles(
            Path.Combine(repoRoot, "src", "Lexora.Presentation"),
            "*.cs",
            SearchOption.AllDirectories)
            .Where(p => !p.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") &&
                        !p.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}") &&
                        (p.Contains($"{Path.DirectorySeparatorChar}Views{Path.DirectorySeparatorChar}") ||
                         p.Contains($"{Path.DirectorySeparatorChar}ViewModels{Path.DirectorySeparatorChar}")))
            .ToList();

        presentationViewsAndVms.Should().NotBeEmpty();

        foreach (var file in presentationViewsAndVms)
        {
            var content = File.ReadAllText(file);
            content.Should().NotContain("LexoraDbContext",
                because: $"View/ViewModel {Path.GetFileName(file)} must never touch LexoraDbContext directly.");
            content.Should().NotContain("using Microsoft.EntityFrameworkCore",
                because: $"View/ViewModel {Path.GetFileName(file)} must never query EF Core directly.");
        }
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Lexora.slnx")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("Could not locate Lexora.slnx repository root.");
    }
}
