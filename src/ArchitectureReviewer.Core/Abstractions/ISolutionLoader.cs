using ArchitectureReviewer.Core.Models;

namespace ArchitectureReviewer.Core.Abstractions;

/// <summary>
/// Service for loading and parsing .NET solutions
/// </summary>
public interface ISolutionLoader
{
    /// <summary>
    /// Loads a solution and returns its workspace representation
    /// </summary>
    Task<SolutionWorkspace> LoadSolutionAsync(string solutionPath, CancellationToken cancellationToken = default);
}