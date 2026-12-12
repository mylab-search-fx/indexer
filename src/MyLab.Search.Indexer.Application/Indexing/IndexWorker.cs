using MyLab.Log.Fluent;
using MyLab.Search.Indexer.Application.Abstraction;
using MyLab.Search.Indexer.Application.Config;
using MyLab.Search.Indexer.Application.Data;
using MyLab.Search.Indexer.Application.Tools;

namespace MyLab.Search.Indexer.Application.Indexing;

public class IndexWorker
    (
        IndexDescription idxDesc,
        IIndexLocker idxLocker,
        ISourceRepositoryFactory srcRepoFactory,
        IDestinationRepositoryFactory destRepoFactory,
        IIndexVersionController idxVerCtrlr,
        ISeedStorage seedStorage,
        IFluentLogger<IndexWorker>? logger = null
    )
{
    public string Name => idxDesc.Name;
    
    public async Task RunAsync(CancellationToken ct)
    {
        var srcRepo = srcRepoFactory.Create(idxDesc);
        var destRepo = destRepoFactory.Create(idxDesc);
        var idxVer = idxVerCtrlr.CalculateVersion(idxDesc);

        while (!ct.IsCancellationRequested)
        {
            TimeSpan idleTimeSpan = TimeSpan.Zero;
            try
            {
                var idxVersionOk = await idxVerCtrlr.CheckoutVersionAsync(idxDesc.Name, idxVer, ct);

                if (!idxVersionOk)
                {
                    logger?.Warning("New version detected").Write();
                    break;
                }

                await PerformIterationAsync(srcRepo, destRepo, ct);

                idleTimeSpan = TimeSpan.FromSeconds(idxDesc.Config.IdleSec);
            }
            catch (Exception e)
            {
                logger?.Error(e).Write();
            }

            logger?.Debug("Iteration idle... ")
                .AndFactIs("time-span", idleTimeSpan)
                .Write();

            await Task.Delay(idleTimeSpan, ct);
        }
    }

    async Task PerformIterationAsync(ISourceRepository srcRepo, IDestinationRepository destRepo, CancellationToken ct)
    {
        var idxLock = await idxLocker.TryLockAsync(idxDesc.Name, ct);
        if (idxLock.Locked)
        {
            logger?.Debug("Index has been locked").Write();

            var workLog = logger != null ? IndexingWorkingLog.Start(logger) : null;

            try
            {
                bool yetLocked;
                var seed = await seedStorage.GetAsync(idxDesc.Name, ct);
                SourceData readData;

                do
                {
                    readData = await srcRepo.ReadAsync(seed, ct);

                    if (readData.NewSeed.HasValue && readData.NewSeed.Value != seed)
                    {
                        seed = readData.NewSeed.Value;
                        await seedStorage.SetAsync(idxDesc.Name, readData.NewSeed.Value, ct);
                    }

                    workLog?.ReportNextPage(readData.Count);

                    await destRepo.WriteAsync(readData, ct);

                    yetLocked = await idxLock.HeartbeatAsync(ct);
                } while (readData.Full && yetLocked && !ct.IsCancellationRequested);
            }
            finally
            {
                await idxLock.DisposeAsync();
                logger?.Debug("Index has been unlocked").Write();
            }
            
            workLog?.StopAndWriteLog();
        }
        else
        {
            logger?.Action("Index is busy").Write();
        }
    }
    
}