using MyLab.Log.Fluent;
using MyLab.Search.Indexer.Application.Abstraction;

namespace MyLab.Search.Indexer.Worker.Services;

public class IndexerBackgroundService(
    IIndexWorkerOrchestrator orchestrator,
    IFluentLogger<IndexerBackgroundService>? logger = null)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger?.Action("Worker started").Write();

        await orchestrator.RunAsync(stoppingToken);

        logger?.Action("Worker stopped").Write();
    }
}