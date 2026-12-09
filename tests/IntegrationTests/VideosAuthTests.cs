using System.Net;
using IntegrationTests.Infrastructure;

namespace IntegrationTests;

[Collection(nameof(IntegrationFixture))]
public sealed class VideosAuthTests(CustomWebApplicationFactory factory)
{
    [Fact]
    public async Task Videos_WithoutJwt_ReturnsUnauthorized()
    {
        var client = factory.CreateClient();
        var response = await client.GetAsync("/bff/videos");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Progresso_WithoutJwt_ReturnsUnauthorized()
    {
        var client = factory.CreateClient();
        var response = await client.GetAsync($"/bff/videos/{Guid.NewGuid():D}/progresso");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
