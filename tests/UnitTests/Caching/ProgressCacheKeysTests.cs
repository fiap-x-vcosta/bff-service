using Application.Caching;

namespace UnitTests.Caching;

public sealed class ProgressCacheKeysTests
{
    [Fact]
    public void ForVideo_UsesDeterministicKey()
    {
        // Arrange
        var videoId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        // Act
        var key = ProgressCacheKeys.ForVideo(videoId);

        // Assert
        Assert.Equal("bff:progresso:11111111-1111-1111-1111-111111111111", key);
    }
}
