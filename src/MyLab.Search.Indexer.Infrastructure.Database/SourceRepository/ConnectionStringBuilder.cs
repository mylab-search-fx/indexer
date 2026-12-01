using MyLab.Search.Indexer.Application.Config;
using MySqlConnector;

namespace MyLab.Search.Indexer.Infrastructure.Database.SourceRepository;

static class ConnectionStringBuilder
{
    public static string Build(string origin, IndexDbOverrides? overrides)
    {
        string result = overrides is { ConnectionString: not null }
            ? overrides.ConnectionString
            : origin ?? throw new InvalidOperationException("No connection string found");

        var csBuilder = new MySqlConnectionStringBuilder(result);
        
        if (overrides is { DbName: not null })
            csBuilder.Database = overrides.DbName;
        if (overrides is { User: not null })
            csBuilder.UserID = overrides.User;
        if (overrides is { Password: not null })
            csBuilder.Password = overrides.Password;

        return csBuilder.ConnectionString;
    }
}