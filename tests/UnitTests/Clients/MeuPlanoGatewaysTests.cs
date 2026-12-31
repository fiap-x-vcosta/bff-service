using System.Net;
using System.Text;
using Application.Models;
using Domain.Exceptions;
using Infrastructure.Clients;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace UnitTests.Clients;

public sealed class MeuPlanoGatewaysTests
{
    private static readonly Guid UserId = Guid.Parse("6f1c2f0e-0000-4000-8000-000000000001");

    [Fact]
    public async Task Assinatura_ObterLimites_LeResposta()
    {
        // Arrange
        var handler = new StubHandler("""{"plano":"minimo","maxVideoMb":500,"maxUploadMbMes":2048}""");

        // Act
        var limites = await CriarAssinatura(handler, "k").ObterLimitesAsync(UserId, CancellationToken.None);

        // Assert
        Assert.Equal(new LimitesPlanoDto("minimo", 500, 2048), limites);
        Assert.Equal($"/system/assinatura/limites/{UserId:D}", handler.Path);
        Assert.Equal("k", handler.ServiceKey);
    }

    [Fact]
    public async Task Assinatura_ListarHistorico_LeResposta()
    {
        // Arrange
        var handler = new StubHandler(
            """{"meses":[{"mes":"2026-02","plano":"padrao","maxUploadMbMes":20480}]}""");

        // Act
        var meses = await CriarAssinatura(handler).ListarHistoricoAsync(UserId, 12, CancellationToken.None);

        // Assert
        Assert.Equal([new PlanoDoMesDto("2026-02", "padrao", 20480)], meses);
        Assert.Equal($"/system/assinatura/historico/{UserId:D}?meses=12", handler.Path);
        Assert.Null(handler.ServiceKey);
    }

    [Fact]
    public async Task UsoUpload_ListarUsoMensal_LeResposta()
    {
        // Arrange
        var handler = new StubHandler("""{"meses":[{"mes":"2026-02","bytesEnviados":5368709120}]}""");

        // Act
        var meses = await CriarUso(handler).ListarUsoMensalAsync(UserId, 12, CancellationToken.None);

        // Assert
        Assert.Equal([new UsoDoMesDto("2026-02", 5368709120)], meses);
        Assert.Equal($"/system/upload/usuarios/{UserId:D}/uso?meses=12", handler.Path);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound, "{}")]
    [InlineData(HttpStatusCode.InternalServerError, "{}")]
    [InlineData(HttpStatusCode.OK, "{}")]
    [InlineData(HttpStatusCode.OK, "null")]
    [InlineData(HttpStatusCode.OK, "nao-json")]
    [InlineData(HttpStatusCode.OK, """{"plano":null,"maxVideoMb":500,"maxUploadMbMes":2048}""")]
    public async Task RespostaInutilizavel_LancaIndisponivel(HttpStatusCode statusCode, string body)
    {
        // Arrange
        var handler = new StubHandler(body, statusCode);

        // Act / Assert
        await Assert.ThrowsAsync<DownstreamUnavailableException>(() =>
            CriarAssinatura(handler).ObterLimitesAsync(UserId, CancellationToken.None));
        await Assert.ThrowsAsync<DownstreamUnavailableException>(() =>
            CriarUso(handler).ListarUsoMensalAsync(UserId, 12, CancellationToken.None));
    }

    [Fact]
    public async Task CanceladoPeloCaller_Propaga()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        // Act / Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            CriarAssinatura(new StubHandler("{}")).ObterLimitesAsync(UserId, cts.Token));
    }

    private static AssinaturaGateway CriarAssinatura(StubHandler handler, string? serviceKey = null) =>
        new(CriarHttp(handler), CriarConfig(serviceKey), NullLogger<AssinaturaGateway>.Instance);

    private static UsoUploadGateway CriarUso(StubHandler handler) =>
        new(CriarHttp(handler), CriarConfig(null), NullLogger<UsoUploadGateway>.Instance);

    private static HttpClient CriarHttp(StubHandler handler) =>
        new(handler) { BaseAddress = new Uri("http://downstream/") };

    private static IConfiguration CriarConfig(string? serviceKey) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ServiceAuth:Key"] = serviceKey })
            .Build();

    private sealed class StubHandler(string body, HttpStatusCode statusCode = HttpStatusCode.OK) : HttpMessageHandler
    {
        public string? Path { get; private set; }

        public string? ServiceKey { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Path = request.RequestUri?.PathAndQuery;
            ServiceKey = request.Headers.TryGetValues("X-Service-Key", out var values)
                ? values.Single()
                : null;
            return Task.FromResult(new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            });
        }
    }
}
