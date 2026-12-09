namespace Application.Abstractions.Caching;

public interface IProgressCache
{
    Task<string?> GetAsync(Guid videoId, CancellationToken cancellationToken);

    Task SetAsync(Guid videoId, string payload, TimeSpan ttl, CancellationToken cancellationToken);
}
