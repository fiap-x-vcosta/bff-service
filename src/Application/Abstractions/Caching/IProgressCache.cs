namespace Application.Abstractions.Caching;

public interface IProgressCache
{
    Task<string?> GetAsync(Guid userId, Guid videoId, CancellationToken cancellationToken);

    Task SetAsync(Guid userId, Guid videoId, string payload, TimeSpan ttl, CancellationToken cancellationToken);
}
