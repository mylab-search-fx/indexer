using MyLab.Log.ExceptionModel;
using MyLab.Log.Fluent;
using MyLab.Search.Indexer.Application.Abstraction;
using MyLab.Search.Indexer.Application.Data;
using OpenSearch.Client;

namespace MyLab.Search.Indexer.Infrastructure.OpenSearch.DestinationRepository;

class OpenSearchDestinationRepository
(
    string indexName, 
    IOpenSearchClient opensearch,
    IFluentLogger? logger = null
) : IDestinationRepository
{
    
    public async Task WriteAsync(SourceData data, CancellationToken ct)
    {
        if (data.Items.Length == 0)
            return;

        logger?.Debug("Start index data")
            .AndFactIs("index", indexName)
            .AndFactIs("count", data.Count)
            .Write();

        var indexResult = await opensearch.BulkAsync(
            b => b.Index(indexName)
                .IndexMany(
                    data.Items, 
                    (descriptor, item) => descriptor.Id(item.Id.Value?.ToString())
                ), 
            ct
        );

        if (indexResult.IsValid && !indexResult.Errors)
        {
            logger?.Action("Data has been indexed")
                .AndFactIs("index", indexName)
                .AndFactIs("count", data.Count)
                .AndFactIs("took-ms", indexResult.Took)
                .Write();
        }
        else
        {
            throw new InvalidOperationException("Indexing request error")
                .AndFactIs("exception", indexResult.OriginalException)
                .AndFactIs("server-error", indexResult.ServerError)
                .AndFactIs("debug", indexResult.DebugInformation);
        }
    }
}