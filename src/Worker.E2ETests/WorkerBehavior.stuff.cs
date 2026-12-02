using Infrastructure.Database.IntegrationTests;
using Infrastructure.OpenSearch.IntegrationTests;
using Infrastructure.Redis.IntegrationTests;
using LinqToDB;
using LinqToDB.Data;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MyLab.Db;
using MyLab.Log.XUnit;
using MyLab.Search.Indexer.Application.Config;
using MyLab.Search.Indexer.Infrastructure.Database;
using MyLab.Search.Indexer.Infrastructure.Database.SourceRepository;
using MyLab.Search.Indexer.Infrastructure.FileSystem;
using OpenSearch.Client;
using Xunit.Abstractions;

namespace Worker.E2ETests;

public partial class WorkerBehavior :
    IClassFixture<IndexerDbCleanerFixture>,
    IClassFixture<SourceDbFixture>,
    IClassFixture<SourceDb2Fixture>,
    IClassFixture<SourceDbCreatorFixture>,
    IClassFixture<SourceDb2CreatorFixture>,
    IClassFixture<TestOpenSearchIndex1Fixture>,
    IClassFixture<TestOpenSearchIndex2Fixture>,
    IAsyncLifetime
{
    IDbManager Src1Db => _source1Fxt.Manager;
    IDbManager Src2Db => _source2Fxt.Manager;
    readonly IndexerDbCleanerFixture _indexerDbCleanerFxt;
    readonly ITestOutputHelper _output;

    IServiceProvider? _app;
    DirectoryInfo? _configDir;
    readonly SourceDbFixture _source1Fxt;
    readonly SourceDb2Fixture _source2Fxt;
    readonly TestOpenSearchIndex1Fixture _opensearchIndex1Fxt;
    readonly TestOpenSearchIndex2Fixture _opensearchIndex2Fxt;

    static readonly bool DebugMode = true;

    public WorkerBehavior
    (
        IndexerDbCleanerFixture indexerDbCleanerFxt,
        SourceDbFixture source1Fxt,
        SourceDb2Fixture source2Fxt,
        TestOpenSearchIndex1Fixture opensearchIndex1Fxt,
        TestOpenSearchIndex2Fixture opensearchIndex2Fxt,
        ITestOutputHelper output
    )
    {
        _opensearchIndex1Fxt = opensearchIndex1Fxt;
        _opensearchIndex2Fxt = opensearchIndex2Fxt;
        _indexerDbCleanerFxt = indexerDbCleanerFxt;
        _source1Fxt = source1Fxt;
        _source2Fxt = source2Fxt;

        if (DebugMode)
        {
            _source1Fxt.Output = output;
            _source2Fxt.Output = output;
        }

        _output = output;
    }

    public async Task InitializeAsync()
    {
        await WriteConfigsAsync();

        await DbTestTools.CreateOrResetTestTableAsync(Src1Db);
        await DbTestTools.CreateOrResetTestTableAsync(Src2Db);

        await _opensearchIndex1Fxt.CleanupAsync();

        CreateApp();
    }

    public async Task DisposeAsync()
    {
        await DbTestTools.DropTestTableAsync(Src1Db);
        await DbTestTools.DropTestTableAsync(Src2Db);
        await _indexerDbCleanerFxt.CleanupAsync();
        
        await _opensearchIndex1Fxt.CleanupAsync();

        if (_configDir is {Exists:true})
            _configDir.Delete(true);
    }

    void CreateApp()
    {
        var dbConfig = new MemoryConfigurationSource
        {
            InitialData = new Dictionary<string, string?>
            {
                { "DB:" + DbConnectionStringNames.Indexer, DbTestTools.CreateCs(DbTestTools.IndexerDbName) },
                { $"DB:{DbConnectionStringNames.Source}:ConnectionString", DbTestTools.CreateCs("{Database}", "{User}", "{Password}") },
                { $"DB:{DbConnectionStringNames.Source}:User", "wrong_user_to_override_in_index_conf" },
                { $"DB:{DbConnectionStringNames.Source}:Password", "wrong_pass_to_override_in_index_conf" },
                { $"DB:{DbConnectionStringNames.Source}:Database", "wrong_db_to_override_in_index_conf" },
            }
        };

        var cfg = new ConfigurationBuilder()
            .Add(dbConfig)
            .Build();
        
        _app = new ServiceCollection()
            .AddLogging(b =>
            {
                var r = b.AddXUnit(_output);

                if (DebugMode)
                {
                    r.AddFilter(l => l >= Microsoft.Extensions.Logging.LogLevel.Debug);
                }
            })
            .AddWorker()
            .ConfigureWorker(cfg)
            .ConfigureIndexerAppLogic(o =>
            {
                // nothing
            })
            .ConfigureFileSystemInfrastructure(o =>
            {
                o.ConfigPath = _configDir!.FullName;
            })
            .ConfigureOpenSearchInfrastructure(o =>
            {
                // nothing
            },
            OpenSearchTestTools.ConfigureLocalOpenSearch)
            .ConfigureRedisInfrastructure(RedisTestTools.ConfigureLocalRedis)
            .BuildServiceProvider();
    }

    async Task WriteConfigsAsync()
    {
        _configDir = Directory.CreateTempSubdirectory("mylab-indexer-test");

        var index1Config = new IndexConfig
            (
                PageSize: 10, 
                IdleSec: 0,
                DbOverrides: new IndexDbOverrides
                    (
                        DbName: _source1Fxt.DbName,
                        User: DbTestTools.DefaultUser,
                        Password: DbTestTools.DefaultPassword
                    )
            );

        var index2Config = new IndexConfig
        (
            PageSize: 10,
            IdleSec: 0,
            DbOverrides: new IndexDbOverrides
                (
                    DbName: _source2Fxt.DbName, 
                    User: DbTestTools.DefaultUser, 
                    Password: DbTestTools.DefaultPassword
                )
        );

        await IndexDescriptionFileTool.WriteAllIndexDescAsync
        (
            [
                DbTestTools.CreateIntSeedIndex(index1Config, _opensearchIndex1Fxt.IndexName),
                DbTestTools.CreateDtSeedIndex(index2Config, _opensearchIndex2Fxt.IndexName)
            ],
            _configDir.FullName
        );
    }

    async Task<IAsyncDisposable> StartAppAsync()
    {
        if (_app == null) throw new InvalidOperationException("App was not created");
        
        await Task.WhenAll(_app.GetServices<IHostedService>().Select(h => h.StartAsync(CancellationToken.None)));

        return new AppStopper(_app);
    }

    async Task<IReadOnlyList<TestDbItem>> WriteItemsAsync(int shift, int cound)
    {
        var items = Enumerable.Range(shift, cound)
            .Select(i => new TestDbItem
            {
                Id = i,
                Value = "value-" + i,
                LastModified = DateTime.Now.AddSeconds(i)
            })
            .ToArray()
            .AsReadOnly();
        
        await Src1Db.DoOnce(configure: o => o.UseMappingSchema(CustomMappingSchema.Schema)).BulkCopyAsync(items);
        await Src2Db.DoOnce(configure: o => o.UseMappingSchema(CustomMappingSchema.Schema)).BulkCopyAsync(items);

        return items;
    }

    async Task<IReadOnlyCollection<TestOpenSearchItem>> ReadIndexedItemsAsync()
    {
        if (_app == null) throw new InvalidOperationException("App was not created");

        var opensearch = _app.GetRequiredService<IOpenSearchClient>();

        if (_opensearchIndex1Fxt.IndexName == null) 
            throw new InvalidOperationException("OpenSearch index is not ready");

        var response = await opensearch.SearchAsync<TestOpenSearchItem>(s => s
            .Index(_opensearchIndex1Fxt.IndexName)
            .Size(200)
            .Query(q => q.MatchAll())
        );

        return response.Documents;
    }

    int FoundCount(IEnumerable<TestDbItem> dbItems, IEnumerable<TestOpenSearchItem> indexedItems)
        => dbItems.Count(dbItm => indexedItems.Any(indexedItm =>
            dbItm.Id == indexedItm.Id &&
            dbItm.Value == indexedItm.Value &&
            DbTestTools.DtToLongAndRound(dbItm.LastModified) == DbTestTools.DtToLongAndRound(indexedItm.LastModified)));

    Task WaitingForIndexer() => Task.Delay(2000);

    class AppStopper : IAsyncDisposable
    {
        readonly IServiceProvider _serviceProvider;

        public AppStopper(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public async ValueTask DisposeAsync()
        {
            await Task.WhenAll(_serviceProvider.GetServices<IHostedService>().Select(h => h.StopAsync(CancellationToken.None)));
        }
    }
}