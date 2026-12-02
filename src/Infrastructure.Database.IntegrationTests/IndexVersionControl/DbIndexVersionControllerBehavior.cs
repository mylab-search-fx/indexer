using LinqToDB;
using MyLab.Search.Indexer.Infrastructure.Database.IndexVersionControl;

namespace Infrastructure.Database.IntegrationTests.IndexVersionControl;

public partial class DbIndexVersionControllerBehavior
{
    [Fact(Timeout = 10000)]
    public async Task ShouldAcceptVersionWhenItIsNotStoredYet()
    {
        // Arrange
        const string version = "script-alpha";
        const string otherNewerVersion = "script-gamma";
        var otherSameVersionRegistered = new DateTime(2020, 1, 1);
        var otherNewerRegistered = new DateTime(2030, 1, 1);

        await _db.DoOnce().InsertAsync(new IndexVersion
        {
            IndexName = OtherIndexName,
            Value = version,
            Registered = otherSameVersionRegistered
        });

        await _db.DoOnce().InsertAsync(new IndexVersion
        {
            IndexName = OtherIndexName,
            Value = otherNewerVersion,
            Registered = otherNewerRegistered
        });

        var controller = new DbIndexVersionController(_db);

        // Act
        var accepted = await controller.CheckoutVersionAsync(DefaultIndexName, version, CancellationToken.None);

        var stored = await ReadVersionsAsync();

        // Assert
        Assert.True(accepted);
        Assert.Equal(3, stored.Length);
        Assert.Equal(DefaultIndexName, stored[0].IndexName);
        Assert.Equal(version, stored[0].Value);
        Assert.NotEqual(default, stored[0].Registered);
        Assert.Equal(OtherIndexName, stored[1].IndexName);
        Assert.Equal(version, stored[1].Value);
        Assert.Equal(otherSameVersionRegistered, stored[1].Registered);
        Assert.Equal(OtherIndexName, stored[2].IndexName);
        Assert.Equal(otherNewerVersion, stored[2].Value);
        Assert.Equal(otherNewerRegistered, stored[2].Registered);
    }

    [Fact(Timeout = 10000)]
    public async Task ShouldAcceptAndStoreVersionWhenOtherVersionsExist()
    {
        // Arrange
        const string newVersion = "script-alpha";
        const string earlierVersion = "script-beta";
        const string otherNewerVersion = "script-gamma";
        var earlierRegistered = new DateTime(2020, 1, 1);
        var otherSameVersionRegistered = new DateTime(2021, 1, 1);
        var otherNewerRegistered = new DateTime(2030, 1, 1);

        await _db.DoOnce().InsertAsync(new IndexVersion
        {
            IndexName = DefaultIndexName,
            Value = earlierVersion,
            Registered = earlierRegistered
        });

        await _db.DoOnce().InsertAsync(new IndexVersion
        {
            IndexName = OtherIndexName,
            Value = newVersion,
            Registered = otherSameVersionRegistered
        });

        await _db.DoOnce().InsertAsync(new IndexVersion
        {
            IndexName = OtherIndexName,
            Value = otherNewerVersion,
            Registered = otherNewerRegistered
        });

        var controller = new DbIndexVersionController(_db);

        // Act
        var accepted = await controller.CheckoutVersionAsync(DefaultIndexName, newVersion, CancellationToken.None);

        var stored = await ReadVersionsAsync();

        // Assert
        Assert.True(accepted);
        Assert.Equal(4, stored.Length);
        Assert.Equal(DefaultIndexName, stored[0].IndexName);
        Assert.Equal(earlierVersion, stored[0].Value);
        Assert.Equal(earlierRegistered, stored[0].Registered);
        Assert.Equal(DefaultIndexName, stored[1].IndexName);
        Assert.Equal(newVersion, stored[1].Value);
        Assert.True(stored[1].Registered > earlierRegistered);
        Assert.Equal(OtherIndexName, stored[2].IndexName);
        Assert.Equal(newVersion, stored[2].Value);
        Assert.Equal(otherSameVersionRegistered, stored[2].Registered);
        Assert.Equal(OtherIndexName, stored[3].IndexName);
        Assert.Equal(otherNewerVersion, stored[3].Value);
        Assert.Equal(otherNewerRegistered, stored[3].Registered);
    }

    [Fact(Timeout = 10000)]
    public async Task ShouldAcceptVersionWhenItIsTheLatestStored()
    {
        // Arrange
        const string olderVersion = "script-alpha";
        const string latestVersion = "script-beta";
        const string otherNewerVersion = "script-gamma";
        var olderRegistered = new DateTime(2020, 1, 1);
        var latestRegistered = new DateTime(2024, 6, 1);
        var otherRegistered = new DateTime(2030, 1, 1);

        await _db.DoOnce().InsertAsync(new IndexVersion
        {
            IndexName = DefaultIndexName,
            Value = olderVersion,
            Registered = olderRegistered
        });

        await _db.DoOnce().InsertAsync(new IndexVersion
        {
            IndexName = DefaultIndexName,
            Value = latestVersion,
            Registered = latestRegistered
        });

        await _db.DoOnce().InsertAsync(new IndexVersion
        {
            IndexName = OtherIndexName,
            Value = otherNewerVersion,
            Registered = otherRegistered
        });

        var controller = new DbIndexVersionController(_db);

        // Act
        var accepted = await controller.CheckoutVersionAsync(DefaultIndexName, latestVersion, CancellationToken.None);

        var stored = await ReadVersionsAsync();

        // Assert
        Assert.True(accepted);
        Assert.Equal(3, stored.Length);
        Assert.Equal(DefaultIndexName, stored[0].IndexName);
        Assert.Equal(olderVersion, stored[0].Value);
        Assert.Equal(olderRegistered, stored[0].Registered);
        Assert.Equal(DefaultIndexName, stored[1].IndexName);
        Assert.Equal(latestVersion, stored[1].Value);
        Assert.Equal(latestRegistered, stored[1].Registered);
        Assert.Equal(OtherIndexName, stored[2].IndexName);
        Assert.Equal(otherNewerVersion, stored[2].Value);
        Assert.Equal(otherRegistered, stored[2].Registered);
    }

    [Fact(Timeout = 10000)]
    public async Task ShouldRejectVersionWhenANewerOneIsStored()
    {
        // Arrange
        const string olderVersion = "script-alpha";
        const string latestVersion = "script-beta";
        var olderRegistered = new DateTime(2020, 1, 1);
        var latestRegistered = new DateTime(2024, 6, 1);
        var otherRegistered = new DateTime(2030, 1, 1);

        await _db.DoOnce().InsertAsync(new IndexVersion
        {
            IndexName = DefaultIndexName,
            Value = olderVersion,
            Registered = olderRegistered
        });

        await _db.DoOnce().InsertAsync(new IndexVersion
        {
            IndexName = DefaultIndexName,
            Value = latestVersion,
            Registered = latestRegistered
        });

        await _db.DoOnce().InsertAsync(new IndexVersion
        {
            IndexName = OtherIndexName,
            Value = olderVersion,
            Registered = otherRegistered
        });

        var controller = new DbIndexVersionController(_db);

        // Act
        var accepted = await controller.CheckoutVersionAsync(DefaultIndexName, olderVersion, CancellationToken.None);

        var stored = await ReadVersionsAsync();

        // Assert
        Assert.False(accepted);
        Assert.Equal(3, stored.Length);
        Assert.Equal(DefaultIndexName, stored[0].IndexName);
        Assert.Equal(olderVersion, stored[0].Value);
        Assert.Equal(olderRegistered, stored[0].Registered);
        Assert.Equal(DefaultIndexName, stored[1].IndexName);
        Assert.Equal(latestVersion, stored[1].Value);
        Assert.Equal(latestRegistered, stored[1].Registered);
        Assert.Equal(OtherIndexName, stored[2].IndexName);
        Assert.Equal(olderVersion, stored[2].Value);
        Assert.Equal(otherRegistered, stored[2].Registered);
    }
}
