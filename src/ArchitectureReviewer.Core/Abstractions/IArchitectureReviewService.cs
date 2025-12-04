using ArchitectureReviewer.Core.Models;

namespace ArchitectureReviewer.Core.Abstractions;

/// <summary>
/// Root orchestration service for architecture review execution
/// </summary>
public interface IArchitectureReviewService
{
    /// <summary>
    /// Executes a complete architecture review on the specified solution
    /// </summary>
    Task<ArchitectureReviewResult> ExecuteReviewAsync(string solutionPath, ReviewOptions options, CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates that a solution can be reviewed
    /// </summary>
    Task<ValidationResult> ValidateSolutionAsync(string solutionPath, CancellationToken cancellationToken = default);
}