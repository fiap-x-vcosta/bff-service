using Application.Caching;

namespace UnitTests.Caching;

public sealed class ProgressCacheKeysTests
{
    [Fact]
    public void ForVideo_UsesDeterministicKey()
    {
        // Arrange
        var userId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var videoId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        // Act
        var key = ProgressCacheKeys.ForVideo(userId, videoId);

        // Assert
        Assert.Equal(
            "bff:progresso:22222222-2222-2222-2222-222222222222:11111111-1111-1111-1111-111111111111",
            key);
    }
}
