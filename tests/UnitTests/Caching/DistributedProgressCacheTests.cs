using Infrastructure.Caching;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace UnitTests.Caching;

public sealed class DistributedProgressCacheTests
{
    [Fact]
    public async Task GetSet_RoundTripsPayload()
    {
        // Arrange
        var memory = new MemoryDistributedCache(
            Microsoft.Extensions.Options.Options.Create(new MemoryDistributedCacheOptions()));
        var sut = new DistributedProgressCache(memory);
        var videoId = Guid.NewGuid();

        // Act
        await sut.SetAsync(videoId, "{\"n\":1,\"total\":10}", TimeSpan.FromSeconds(3), CancellationToken.None);
        var payload = await sut.GetAsync(videoId, CancellationToken.None);

        // Assert
        Assert.Equal("{\"n\":1,\"total\":10}", payload);
    }

    [Fact]
    public async Task Get_WhenMissing_ReturnsNull()
    {
        // Arrange
        var memory = new MemoryDistributedCache(
            Microsoft.Extensions.Options.Options.Create(new MemoryDistributedCacheOptions()));
        var sut = new DistributedProgressCache(memory);

        // Act
        var payload = await sut.GetAsync(Guid.NewGuid(), CancellationToken.None);

        // Assert
        Assert.Null(payload);
    }
}
