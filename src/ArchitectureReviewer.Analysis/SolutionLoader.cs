using ArchitectureReviewer.Core.Abstractions;
using ArchitectureReviewer.Core.Models;
using Microsoft.Build.Locator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.MSBuild;
using Microsoft.Extensions.Logging;
using ProjectInfo = ArchitectureReviewer.Core.Models.ProjectInfo;

namespace ArchitectureReviewer.Analysis;

/// <summary>
/// Loads and parses .NET solutions using Roslyn MSBuild workspace
/// </summary>
public sealed class SolutionLoader : ISolutionLoader
{
    private readonly ILogger<SolutionLoader> _logger;
    private static bool _msBuildRegistered;
    private static readonly object _lock = new();

    public SolutionLoader(ILogger<SolutionLoader> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        EnsureMSBuildRegistered();
    }

    [Obsolete]
    public async Task<SolutionWorkspace> LoadSolutionAsync(string solutionPath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(solutionPath))
        {
            throw new ArgumentException("Solution path cannot be empty", nameof(solutionPath));
        }

        if (!File.Exists(solutionPath))
        {
            throw new FileNotFoundException($"Solution file not found: {solutionPath}");
        }

        try
        {
            _logger.LogInformation("Loading solution from {Path}", solutionPath);

            var workspace = MSBuildWorkspace.Create();
            workspace.WorkspaceFailed += (sender, args) =>
            {
                if (args.Diagnostic.Kind == WorkspaceDiagnosticKind.Failure)
                {
                    _logger.LogWarning("Workspace diagnostic: {Message}", args.Diagnostic.Message);
                }
            };

            var solution = await workspace.OpenSolutionAsync(solutionPath, cancellationToken: cancellationToken);

            if (solution == null)
            {
                throw new InvalidOperationException("Failed to load solution");
            }

            _logger.LogInformation("Solution loaded: {Name} with {Count} projects",
                solution.FilePath, solution.ProjectIds.Count);

            var projects = await LoadProjectsAsync(solution, cancellationToken);

            return new SolutionWorkspace
            {
                SolutionPath = solutionPath,
                SolutionName = Path.GetFileNameWithoutExtension(solutionPath),
                Projects = projects,
                RoslynWorkspace = workspace
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load solution: {Path}", solutionPath);
            throw;
        }
    }

    private async Task<IReadOnlyList<ProjectInfo>> LoadProjectsAsync(Solution solution, CancellationToken cancellationToken)
    {
        var projects = new List<ProjectInfo>();

        foreach (var project in solution.Projects)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            try
            {
                _logger.LogDebug("Loading project: {Name}", project.Name);

                var compilation = await project.GetCompilationAsync(cancellationToken);
                if (compilation == null)
                {
                    _logger.LogWarning("Could not get compilation for project: {Name}", project.Name);
                    continue;
                }

                var projectInfo = new ProjectInfo
                {
                    ProjectId = project.Id.Id.ToString(),
                    Name = project.Name,
                    FilePath = project.FilePath ?? string.Empty,
                    TargetFramework = GetTargetFramework(compilation),
                    ProjectReferences = project.ProjectReferences
                        .Select(pr => pr.ProjectId.Id.ToString())
                        .ToList(),
                    PackageReferences = GetPackageReferences(compilation)
                };

                projects.Add(projectInfo);
                _logger.LogDebug("Project loaded: {Name} with {RefCount} references",
                    project.Name, projectInfo.ProjectReferences.Count);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to load project: {Name}", project.Name);
            }
        }

        return projects;
    }

    private static string GetTargetFramework(Compilation compilation)
    {
        var frameworkAttribute = compilation.Assembly
            .GetAttributes()
            .FirstOrDefault(a => a.AttributeClass?.Name == "TargetFrameworkAttribute");

        if (frameworkAttribute?.ConstructorArguments.Length > 0)
        {
            return frameworkAttribute.ConstructorArguments[0].Value?.ToString() ?? "Unknown";
        }

        return "Unknown";
    }

    private static IReadOnlyList<PackageReference> GetPackageReferences(Compilation compilation)
    {
        var packages = new List<PackageReference>();

        foreach (var reference in compilation.References)
        {
            if (reference.Display == null) continue;

            var displayName = reference.Display;
            if (displayName.Contains("NuGet", StringComparison.OrdinalIgnoreCase))
            {
                var parts = displayName.Split(Path.DirectorySeparatorChar);
                for (int i = 0; i < parts.Length - 1; i++)
                {
                    if (Version.TryParse(parts[i + 1], out _))
                    {
                        packages.Add(new PackageReference
                        {
                            Name = parts[i],
                            Version = parts[i + 1]
                        });
                        break;
                    }
                }
            }
        }

        return packages.DistinctBy(p => p.Name).ToList();
    }

    private static void EnsureMSBuildRegistered()
    {
        lock (_lock)
        {
            if (_msBuildRegistered) return;

            var instances = MSBuildLocator.QueryVisualStudioInstances().ToList();
            if (instances.Count > 0)
            {
                MSBuildLocator.RegisterInstance(instances.OrderByDescending(i => i.Version).First());
                _msBuildRegistered = true;
            }
            else
            {
                throw new InvalidOperationException("No MSBuild instances found. Please ensure .NET SDK is installed.");
            }
        }
    }
}