using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;

namespace ArchitectureReviewer.Core.Abstractions;

/// <summary>
/// Service for exporting review results
/// </summary>
public interface IReportGenerator
{
    /// <summary>
    /// Exports review results to specified format
    /// </summary>
    Task ExportAsync(ArchitectureReviewResult result, string outputPath, ReportFormat format, CancellationToken cancellationToken = default);
}