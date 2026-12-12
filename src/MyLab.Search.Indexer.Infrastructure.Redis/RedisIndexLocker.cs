using MyLab.Search.Indexer.Application.Abstraction;
using Microsoft.Extensions.Logging;
using MyLab.Log.Dsl;
using MyLab.Log.Fluent;
using MyLab.Redis.Abstractions;

namespace MyLab.Search.Indexer.Infrastructure.Redis;

public class RedisIndexLocker(IRedisService redis, IFluentLogger<RedisIndexLocker>? logger = null) : IIndexLocker
{
    public async Task<IIndexLock> TryLockAsync(string indexId, CancellationToken ct)
    {
        if (!redis.Connected)
        {
            logger?.Warning("Redis is not connected. No locking will occur.").Write();
            return new MockIndexLock();
        }

        var key = "indexer:" + indexId;

        var acquisition = await redis.Lock(key).TryAcquireOnceAsync(ct);

        return acquisition.Acquired 
            ? new RedisIndexLock(acquisition.Lease!) 
            : new UnlockedLock();
    }
}