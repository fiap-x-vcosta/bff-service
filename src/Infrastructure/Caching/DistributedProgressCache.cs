using Application.Abstractions.Caching;
using Application.Caching;
using Microsoft.Extensions.Caching.Distributed;

namespace Infrastructure.Caching;

public sealed class DistributedProgressCache(IDistributedCache cache) : IProgressCache
{
    public async Task<string?> GetAsync(Guid userId, Guid videoId, CancellationToken cancellationToken)
    {
        return await cache.GetStringAsync(ProgressCacheKeys.ForVideo(userId, videoId), cancellationToken);
    }

    public Task SetAsync(
        Guid userId,
        Guid videoId,
        string payload,
        TimeSpan ttl,
        CancellationToken cancellationToken)
    {
        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = ttl
        };
        return cache.SetStringAsync(
            ProgressCacheKeys.ForVideo(userId, videoId),
            payload,
            options,
            cancellationToken);
    }
}
