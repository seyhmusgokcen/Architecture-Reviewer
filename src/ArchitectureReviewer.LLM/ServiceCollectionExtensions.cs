using ArchitectureReviewer.Core.Abstractions;
using ArchitectureReviewer.LLM.DiffGeneration;
using ArchitectureReviewer.LLM.Privacy;
using ArchitectureReviewer.LLM.PromptBuilding;
using Microsoft.Extensions.DependencyInjection;

namespace ArchitectureReviewer.LLM;

/// <summary>
/// Extension methods for registering LLM services
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds LLM suggestion services to the DI container
    /// </summary>
    public static IServiceCollection AddArchitectureLLM(this IServiceCollection services)
    {
        if (services == null) throw new ArgumentNullException(nameof(services));

        services.AddSingleton<PromptBuilder>();
        services.AddSingleton<PIIMasker>();
        services.AddSingleton<TokenBudgetManager>();
        services.AddSingleton<MockLLMService>();
        services.AddSingleton<UnifiedDiffGenerator>();
        services.AddSingleton<ILLMSuggestionService, LLMSuggestionService>();

        return services;
    }
}