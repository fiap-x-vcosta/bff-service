using System.Net;
using IntegrationTests.Infrastructure;

namespace IntegrationTests;

[Collection(nameof(IntegrationFixture))]
public sealed class HealthEndpointTests(CustomWebApplicationFactory factory)
{
    [Fact]
    public async Task Health_ReturnsOk_UnderPathBase()
    {
        var client = factory.CreateClient();
        var response = await client.GetAsync("/bff/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("OK", await response.Content.ReadAsStringAsync());
    }
}
