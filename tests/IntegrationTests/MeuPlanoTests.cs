using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Application.Abstractions.Clients;
using Infrastructure.Clients;
using IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace IntegrationTests;

[Collection(nameof(IntegrationFixture))]
public sealed class MeuPlanoTests(CustomWebApplicationFactory factory)
{
    [Fact]
    public async Task Get_SemToken_Retorna401()
    {
        // Arrange
        using var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/bff/meu-plano");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Get_ComToken_JuntaAssinaturaEUpload()
    {
        // Arrange
        using var client = CriarClient(HttpStatusCode.OK);

        // Act
        var response = await client.GetAsync("/bff/meu-plano");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("padrao", doc.RootElement.GetProperty("plano").GetString());
        Assert.Equal(1024, doc.RootElement.GetProperty("maxVideoMb").GetInt32());
        Assert.Equal(20480, doc.RootElement.GetProperty("maxUploadMbMes").GetInt32());
        var mes = Assert.Single(doc.RootElement.GetProperty("meses").EnumerateArray());
        Assert.Equal("2026-02", mes.GetProperty("mes").GetString());
        Assert.Equal("minimo", mes.GetProperty("plano").GetString());
        Assert.Equal(2048, mes.GetProperty("maxUploadMbMes").GetInt32());
        Assert.Equal(1048576, mes.GetProperty("bytesEnviados").GetInt64());
    }

    [Fact]
    public async Task Get_UploadFora_Retorna503()
    {
        // Arrange
        using var client = CriarClient(HttpStatusCode.InternalServerError);

        // Act
        var response = await client.GetAsync("/bff/meu-plano");

        // Assert
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(503, doc.RootElement.GetProperty("status").GetInt32());
    }

    private HttpClient CriarClient(HttpStatusCode uploadStatus)
    {
        var client = factory
            .WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            {
                services.AddHttpClient<IAssinaturaGateway, AssinaturaGateway>()
                    .ConfigurePrimaryHttpMessageHandler(() => new DownstreamHandler(uploadStatus));
                services.AddHttpClient<IUsoUploadGateway, UsoUploadGateway>()
                    .ConfigurePrimaryHttpMessageHandler(() => new DownstreamHandler(uploadStatus));
            }))
            .CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestJwt.CreateToken(Guid.NewGuid()));
        return client;
    }

    private sealed class DownstreamHandler(HttpStatusCode uploadStatus) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var path = request.RequestUri?.AbsolutePath ?? string.Empty;
            var (status, body) = path switch
            {
                _ when path.StartsWith("/system/assinatura/limites/", StringComparison.Ordinal) =>
                    (HttpStatusCode.OK, """{"plano":"padrao","maxVideoMb":1024,"maxUploadMbMes":20480}"""),
                _ when path.StartsWith("/system/assinatura/historico/", StringComparison.Ordinal) =>
                    (HttpStatusCode.OK,
                        """{"meses":[{"mes":"2026-02","plano":"minimo","maxUploadMbMes":2048}]}"""),
                _ when path.StartsWith("/system/upload/usuarios/", StringComparison.Ordinal) =>
                    (uploadStatus, """{"meses":[{"mes":"2026-02","bytesEnviados":1048576}]}"""),
                _ => (HttpStatusCode.NotFound, "{}")
            };
            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            });
        }
    }
}
