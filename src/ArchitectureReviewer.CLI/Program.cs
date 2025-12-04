using System.CommandLine;
using ArchitectureReviewer.Analysis;
using ArchitectureReviewer.Analysis.RuleEngine;
using ArchitectureReviewer.Analysis.SmellDetection;
using ArchitectureReviewer.CLI.Commands;
using ArchitectureReviewer.CLI.Reporting;
using ArchitectureReviewer.Core.Abstractions;
using ArchitectureReviewer.Core.DependencyInjection;
using ArchitectureReviewer.Embeddings;
using ArchitectureReviewer.Graph;
using ArchitectureReviewer.LLM;
using ArchitectureReviewer.ML;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ArchitectureReviewer.CLI;

public class Program
{
    public static async Task<int> Main(string[] args)
    {
        var host = CreateHostBuilder(args).Build();

        var rootCommand = new RootCommand("Architecture Reviewer for .NET Solutions");

        var reviewCommand = new ReviewCommand();
        rootCommand.AddCommand(reviewCommand);

        reviewCommand.Handler = new ReviewCommandHandler(host.Services);

        return await rootCommand.InvokeAsync(args);
    }

    private static IHostBuilder CreateHostBuilder(string[] args)
    {
        return Host.CreateDefaultBuilder(args)
            .ConfigureServices((context, services) =>
            {
                var configPath = "config.json";

                if (File.Exists(configPath))
                {
                    services.AddArchitectureReviewerCoreAsync(configPath).Wait();
                }
                else
                {
                    services.AddArchitectureReviewerCoreWithDefaults();
                }

                services.AddArchitectureAnalysis();
                services.AddArchitectureGraph();
                services.AddArchitectureMachineLearning();
                services.AddArchitectureEmbeddings();
                services.AddArchitectureLLM();

                services.AddSingleton<IArchitectureSmellDetector, ArchitectureSmellDetectorService>();
                services.AddSingleton<IRuleEngine, RuleEngineService>();
                services.AddSingleton<IReportGenerator, ReportGenerator>();

                services.AddSingleton<ReviewCommandExecutor>();

                services.AddLogging(builder =>
                {
                    builder.SetMinimumLevel(LogLevel.Information);
                });
            });
    }
}

internal class ReviewCommandHandler : System.CommandLine.Invocation.ICommandHandler
{
    private readonly IServiceProvider _services;

    public ReviewCommandHandler(IServiceProvider services)
    {
        _services = services;
    }

    public int Invoke(System.CommandLine.Invocation.InvocationContext context)
    {
        return InvokeAsync(context).GetAwaiter().GetResult();
    }

    public Task<int> InvokeAsync(System.CommandLine.Invocation.InvocationContext context)
    {
        try
        {
            // Add the IServiceProvider parameter to the lambda
            context.BindingContext.AddService(typeof(IServiceProvider), _ => _services);
            context.BindingContext.AddService(typeof(ReviewCommandExecutor), sp => sp.GetRequiredService<ReviewCommandExecutor>());

            return Task.FromResult(0);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
            return Task.FromResult(1);
        }
    }
}