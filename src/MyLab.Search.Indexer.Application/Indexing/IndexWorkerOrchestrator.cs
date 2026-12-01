using MyLab.Log.Dsl;
using MyLab.Search.Indexer.Application.Abstraction;

namespace MyLab.Search.Indexer.Application.Indexing;

class IndexWorkerOrchestrator(IndexWorkerFactory factory, IDslLogger<IndexWorkerOrchestrator>? log = null) : IIndexWorkerOrchestrator
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var workers = await factory.CreateAllAsync(cancellationToken) 
                      ?? throw new NullReferenceException("factory.CreateAll()");

        log?.Action("Workers has been created")
            .AndFactIs("workers-count", workers.Count)
            .AndFactIs("workers-list", string.Join(", ", workers.Select(w => w.Name)))
            .Write();

        await Task.WhenAll(workers.Select(w => RunAsync(w, cancellationToken)));
    }

    async Task RunAsync(IndexWorker worker, CancellationToken cancellationToken)
    {
        IDisposable? logScope = null;
            
        if (log != null)
        {
            var scopedFacts = new Dictionary<string, object>
            {
                { "index", worker.Name }
            };

            logScope = log.BeginScope(scopedFacts);
        }

        log?.Action("Index worker iteration started").Write();

        try
        {
            await worker.RunAsync(cancellationToken);
        }
        catch (TaskCanceledException)
        {
            //norm
        }
        catch (Exception e)
        {
            log?.Error("Index worker iteration error", e).Write();
        }
        finally
        {
            logScope?.Dispose();
            log?.Action("Index worker iteration end").Write();
        }
    }
}