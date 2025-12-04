namespace ArchitectureReviewer.Core.Configuration;

/// <summary>
/// Logging configuration
/// </summary>
public sealed class LoggingConfiguration
{
    public string MinimumLevel { get; set; } = "Information";
    public bool WriteToFile { get; set; } = true;
    public bool WriteToConsole { get; set; } = true;
    public required string LogFilePath { get; init; }
    public int RetainedFileCountLimit { get; set; } = 7;
}