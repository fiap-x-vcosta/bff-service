using Application.Abstractions.Caching;
using Application.Caching;
using Microsoft.Extensions.Caching.Distributed;

namespace Infrastructure.Caching;

public sealed class DistributedProgressCache(IDistributedCache cache) : IProgressCache
{
    public async Task<string?> GetAsync(Guid videoId, CancellationToken cancellationToken)
    {
        return await cache.GetStringAsync(ProgressCacheKeys.ForVideo(videoId), cancellationToken);
    }

    public Task SetAsync(Guid videoId, string payload, TimeSpan ttl, CancellationToken cancellationToken)
    {
        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = ttl
        };
        return cache.SetStringAsync(ProgressCacheKeys.ForVideo(videoId), payload, options, cancellationToken);
    }
}
