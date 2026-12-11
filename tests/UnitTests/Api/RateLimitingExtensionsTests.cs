using Api.Extensions;

namespace UnitTests.Api;

public sealed class RateLimitingExtensionsTests
{
    [Fact]
    public void PermitLimit_IsAtLeastThreeHundredPerMinute()
    {
        Assert.True(RateLimitingExtensions.PermitLimitPerWindow >= 300);
        Assert.Equal(60, RateLimitingExtensions.Window.TotalSeconds);
    }
}
