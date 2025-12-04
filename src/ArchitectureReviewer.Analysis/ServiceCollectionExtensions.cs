using ArchitectureReviewer.Analysis.Analyzers;
using ArchitectureReviewer.Analysis.Interfaces;
using ArchitectureReviewer.Core.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace ArchitectureReviewer.Analysis;

/// <summary>
/// Extension methods for registering analysis services
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds Roslyn-based code analysis services to the DI container
    /// </summary>
    public static IServiceCollection AddArchitectureAnalysis(this IServiceCollection services)
    {
        if (services == null) throw new ArgumentNullException(nameof(services));

        services.AddSingleton<ISolutionLoader, SolutionLoader>();
        services.AddSingleton<ICodeAnalysisService, CodeAnalysisService>();

        services.AddSingleton<ITypeAnalyzer, TypeAnalyzer>();
        services.AddSingleton<IMethodAnalyzer, MethodAnalyzer>();
        services.AddSingleton<IInvocationAnalyzer, InvocationAnalyzer>();
        services.AddSingleton<ISemanticAnalyzer, SemanticAnalyzer>();

        return services;
    }
}