using MyLab.DbTest;
using MyLab.Search.Indexer.Infrastructure.Database;

namespace Infrastructure.Database.IntegrationTests;

public class SourceDbFixture : RemoteDbFixture
{
    public string DbName => DbTestTools.SourceDbName;

    public SourceDbFixture() :
        base
        (
            new MariaDb10DataProvider(),
            DbTestTools.CreateCs(DbTestTools.SourceDbName)
        )
    {

    }
}