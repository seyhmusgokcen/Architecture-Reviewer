using ArchitectureReviewer.Core.Configuration;
using ArchitectureReviewer.Core.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;


namespace ArchitectureReviewer.Core.Providers;

/// <summary>
/// Service provider factory for architecture reviewer
/// </summary>
public sealed class ArchitectureReviewerServiceProvider : IDisposable
{
    private readonly ServiceProvider _provider;
    private bool _disposed;

    private ArchitectureReviewerServiceProvider(ServiceProvider provider)
    {
        _provider = provider ?? throw new ArgumentNullException(nameof(provider));
    }

    /// <summary>
    /// Creates a service provider with specified configuration
    /// </summary>
    public static ArchitectureReviewerServiceProvider Create(ReviewerConfiguration configuration)
    {
        var services = new ServiceCollection();
        services.AddArchitectureReviewerCore(configuration);

        var provider = services.BuildServiceProvider();
        return new ArchitectureReviewerServiceProvider(provider);
    }

    /// <summary>
    /// Creates a service provider with configuration from file
    /// </summary>
    public static async Task<ArchitectureReviewerServiceProvider> CreateAsync(string configPath)
    {
        var services = new ServiceCollection();
        services.AddLogging(builder => builder.AddConsole());

        await services.AddArchitectureReviewerCoreAsync(configPath);

        var provider = services.BuildServiceProvider();
        return new ArchitectureReviewerServiceProvider(provider);
    }

    /// <summary>
    /// Creates a service provider with default configuration
    /// </summary>
    public static ArchitectureReviewerServiceProvider CreateDefault()
    {
        var services = new ServiceCollection();
        services.AddLogging(builder => builder.AddConsole());
        services.AddArchitectureReviewerCoreWithDefaults();

        var provider = services.BuildServiceProvider();
        return new ArchitectureReviewerServiceProvider(provider);
    }

    /// <summary>
    /// Gets a required service from the provider
    /// </summary>
    public T GetRequiredService<T>() where T : notnull
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return _provider.GetRequiredService<T>();
    }

    /// <summary>
    /// Gets a service from the provider
    /// </summary>
    public T? GetService<T>()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return _provider.GetService<T>();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _provider?.Dispose();
        _disposed = true;
    }
}