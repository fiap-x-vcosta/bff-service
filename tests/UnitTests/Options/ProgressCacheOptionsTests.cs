using Application.Options;

namespace UnitTests.Options;

public sealed class ProgressCacheOptionsTests
{
    [Fact]
    public void DefaultTtl_IsThreeSeconds()
    {
        // Arrange
        var options = new ProgressCacheOptions();

        // Act / Assert
        Assert.Equal(3, ProgressCacheOptions.DefaultTtlSeconds);
        Assert.Equal(TimeSpan.FromSeconds(3), options.Ttl);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void InvalidTtl_FallsBackToDefault(int ttlSeconds)
    {
        // Arrange
        var options = new ProgressCacheOptions { TtlSeconds = ttlSeconds };

        // Act / Assert
        Assert.Equal(TimeSpan.FromSeconds(ProgressCacheOptions.DefaultTtlSeconds), options.Ttl);
    }
}
