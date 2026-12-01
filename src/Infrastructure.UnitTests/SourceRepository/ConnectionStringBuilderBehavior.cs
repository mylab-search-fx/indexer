using MyLab.Search.Indexer.Application.Config;
using MyLab.Search.Indexer.Infrastructure.Database.SourceRepository;

namespace Infrastructure.UnitTests.SourceRepository;

public class ConnectionStringBuilderBehavior
{
    [Fact]
    public void ShouldKeepCredentialsWhenOverridesAreNull()
    {
        // Arrange
        const string origin = "Server=127.0.0.1;Database=catalog;Uid=reader;Pwd=secret;";

        // Act
        var connectionString = ConnectionStringBuilder.Build(origin, null);

        // Assert
        Assert.Equal("Server=127.0.0.1;User ID=reader;Password=secret;Database=catalog", connectionString);
    }

    [Fact]
    public void ShouldKeepCredentialsWhenOverrideValuesAreNull()
    {
        // Arrange
        const string origin = "Server=127.0.0.1;Database=catalog;Uid=reader;Pwd=secret;";
        var overrides = new IndexDbOverrides();

        // Act
        var connectionString = ConnectionStringBuilder.Build(origin, overrides);

        // Assert
        Assert.Equal("Server=127.0.0.1;User ID=reader;Password=secret;Database=catalog", connectionString);
    }

    [Fact]
    public void ShouldUseOverrideConnectionString()
    {
        // Arrange
        const string origin = "Server=127.0.0.1;Database=catalog;";
        const string overrideConnectionString = "Server=10.0.0.2;Database=archive;";

        var overrides = new IndexDbOverrides(ConnectionString: overrideConnectionString);

        // Act
        var connectionString = ConnectionStringBuilder.Build(origin, overrides);

        // Assert
        Assert.Equal("Server=10.0.0.2;Database=archive", connectionString);
    }

    [Fact]
    public void ShouldUseOverrideConnectionStringWhenOriginIsMissing()
    {
        // Arrange
        const string overrideConnectionString = "Server=10.0.0.2;Database=archive;";
        var overrides = new IndexDbOverrides(ConnectionString: overrideConnectionString);

        // Act
        var connectionString = ConnectionStringBuilder.Build(null!, overrides);

        // Assert
        Assert.Equal("Server=10.0.0.2;Database=archive", connectionString);
    }

    [Fact]
    public void ShouldThrowWhenConnectionStringIsMissing()
    {
        // Arrange

        // Act
        var error = Record.Exception(() => ConnectionStringBuilder.Build(null!, null));

        // Assert
        var invalid = Assert.IsType<InvalidOperationException>(error);
        Assert.Equal("No connection string found", invalid.Message);
    }

    [Fact]
    public void ShouldReplaceDatabaseName()
    {
        // Arrange
        const string origin = "Server=127.0.0.1;Database=old;Uid=reader;Pwd=secret;";
        const string databaseName = "catalog";

        var overrides = new IndexDbOverrides(DbName: databaseName);

        // Act
        var connectionString = ConnectionStringBuilder.Build(origin, overrides);

        // Assert
        Assert.Equal("Server=127.0.0.1;User ID=reader;Password=secret;Database=catalog", connectionString);
    }

    [Fact]
    public void ShouldReplaceUser()
    {
        // Arrange
        const string origin = "Server=127.0.0.1;Database=catalog;Uid=old;Pwd=secret;";
        const string user = "reader";

        var overrides = new IndexDbOverrides(User: user);

        // Act
        var connectionString = ConnectionStringBuilder.Build(origin, overrides);

        // Assert
        Assert.Equal("Server=127.0.0.1;User ID=reader;Password=secret;Database=catalog", connectionString);
    }

    [Fact]
    public void ShouldReplacePassword()
    {
        // Arrange
        const string origin = "Server=127.0.0.1;Database=catalog;Uid=reader;Pwd=old;";
        const string password = "secret";

        var overrides = new IndexDbOverrides(Password: password);

        // Act
        var connectionString = ConnectionStringBuilder.Build(origin, overrides);

        // Assert
        Assert.Equal("Server=127.0.0.1;User ID=reader;Password=secret;Database=catalog", connectionString);
    }

    [Fact]
    public void ShouldReplaceDatabaseUserAndPassword()
    {
        // Arrange
        const string origin = "Server=127.0.0.1;Database=old;Uid=old;Pwd=old;";
        const string databaseName = "catalog";
        const string user = "reader";
        const string password = "secret";

        var overrides = new IndexDbOverrides(DbName: databaseName, User: user, Password: password);

        // Act
        var connectionString = ConnectionStringBuilder.Build(origin, overrides);

        // Assert
        Assert.Equal("Server=127.0.0.1;User ID=reader;Password=secret;Database=catalog", connectionString);
    }

    [Fact]
    public void ShouldReplaceCredentialsInOverrideConnectionString()
    {
        // Arrange
        const string origin = "Server=127.0.0.1;Database=origin;";
        const string overrideConnectionString = "Server=10.0.0.2;Database=old;Uid=old;Pwd=old;";
        const string databaseName = "catalog";
        const string user = "reader";
        const string password = "secret";

        var overrides = new IndexDbOverrides(
            ConnectionString: overrideConnectionString,
            DbName: databaseName,
            User: user,
            Password: password);

        // Act
        var connectionString = ConnectionStringBuilder.Build(origin, overrides);

        // Assert
        Assert.Equal("Server=10.0.0.2;User ID=reader;Password=secret;Database=catalog", connectionString);
    }

    [Fact]
    public void ShouldReplaceDatabaseNameSpecifiedAsInitialCatalog()
    {
        // Arrange
        const string origin = "Server=127.0.0.1;Initial Catalog=old;";
        const string databaseName = "catalog";

        var overrides = new IndexDbOverrides(DbName: databaseName);

        // Act
        var connectionString = ConnectionStringBuilder.Build(origin, overrides);

        // Assert
        Assert.Equal("Server=127.0.0.1;Database=catalog", connectionString);
    }

    [Fact]
    public void ShouldAddDatabaseNameWhenItIsMissing()
    {
        // Arrange
        const string origin = "Server=127.0.0.1;Port=13306;SslMode=None;AllowPublicKeyRetrieval=True";
        const string databaseName = "catalog";

        var overrides = new IndexDbOverrides(DbName: databaseName);

        // Act
        var connectionString = ConnectionStringBuilder.Build(origin, overrides);

        // Assert
        Assert.Equal(
            "Server=127.0.0.1;Port=13306;Database=catalog;SSL Mode=None;Allow Public Key Retrieval=True",
            connectionString);
    }

    [Fact]
    public void ShouldAddUserWhenItIsMissing()
    {
        // Arrange
        const string origin = "Server=127.0.0.1;Port=13306;SslMode=None;AllowPublicKeyRetrieval=True";
        const string user = "reader";

        var overrides = new IndexDbOverrides(User: user);

        // Act
        var connectionString = ConnectionStringBuilder.Build(origin, overrides);

        // Assert
        Assert.Equal(
            "Server=127.0.0.1;Port=13306;User ID=reader;SSL Mode=None;Allow Public Key Retrieval=True",
            connectionString);
    }

    [Fact]
    public void ShouldAddPasswordWhenItIsMissing()
    {
        // Arrange
        const string origin = "Server=127.0.0.1;Port=13306;SslMode=None;AllowPublicKeyRetrieval=True";
        const string password = "secret";

        var overrides = new IndexDbOverrides(Password: password);

        // Act
        var connectionString = ConnectionStringBuilder.Build(origin, overrides);

        // Assert
        Assert.Equal(
            "Server=127.0.0.1;Port=13306;Password=secret;SSL Mode=None;Allow Public Key Retrieval=True",
            connectionString);
    }

    [Fact]
    public void ShouldAddMissingCredentials()
    {
        // Arrange
        const string origin = "Server=127.0.0.1;Port=13306;SslMode=None;AllowPublicKeyRetrieval=True";
        const string databaseName = "catalog";
        const string user = "reader";
        const string password = "secret";

        var overrides = new IndexDbOverrides(DbName: databaseName, User: user, Password: password);

        // Act
        var connectionString = ConnectionStringBuilder.Build(origin, overrides);

        // Assert
        Assert.Equal(
            "Server=127.0.0.1;Port=13306;User ID=reader;Password=secret;Database=catalog;SSL Mode=None;Allow Public Key Retrieval=True",
            connectionString);
    }

    [Fact]
    public void ShouldReplaceDatabaseNameRegardlessOfKeyCase()
    {
        // Arrange
        const string origin = "server=127.0.0.1;database=old;";
        const string databaseName = "catalog";

        var overrides = new IndexDbOverrides(DbName: databaseName);

        // Act
        var connectionString = ConnectionStringBuilder.Build(origin, overrides);

        // Assert
        Assert.Equal("Server=127.0.0.1;Database=catalog", connectionString);
    }

    [Fact]
    public void ShouldSetEmptyDatabaseName()
    {
        // Arrange
        const string origin = "Server=127.0.0.1;Database=old;";
        const string databaseName = "";

        var overrides = new IndexDbOverrides(DbName: databaseName);

        // Act
        var connectionString = ConnectionStringBuilder.Build(origin, overrides);

        // Assert
        Assert.Equal("Server=127.0.0.1;Database=", connectionString);
    }
}
