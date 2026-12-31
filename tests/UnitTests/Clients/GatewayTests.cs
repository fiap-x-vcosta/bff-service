using System.Net;
using System.Text;
using System.Text.Json;
using Application.Models;
using Domain.Exceptions;
using Infrastructure.Clients;
using Microsoft.Extensions.Configuration;

namespace UnitTests.Clients;

public sealed class GatewayTests
{
    [Fact]
    public async Task AutenticacaoGateway_PostsAndGets()
    {
        var handler = new StubHandler((_, _) =>
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"ok\":true}", Encoding.UTF8, "application/json")
            });
        using var http = CreateClient(handler, "http://auth/");
        var sut = new AutenticacaoGateway(http);

        var registro = await sut.RegistrarAsync("{}", CancellationToken.None);
        var login = await sut.LoginAsync("{}", CancellationToken.None);
        var jwks = await sut.GetJwksAsync(CancellationToken.None);

        Assert.Equal(200, registro.StatusCode);
        Assert.Equal(200, login.StatusCode);
        Assert.Equal(200, jwks.StatusCode);
        Assert.Contains(handler.Paths, p => p.Contains("registro", StringComparison.Ordinal));
        Assert.Contains(handler.Paths, p => p.Contains("login", StringComparison.Ordinal));
        Assert.Contains(handler.Paths, p => p.Contains("jwks", StringComparison.Ordinal));
    }

    [Fact]
    public async Task UploadGateway_Listar_ParsesAndMaps()
    {
        var videoId = Guid.NewGuid();
        var criadoEm = DateTime.UtcNow;
        var payload = JsonSerializer.Serialize(new
        {
            items = new[]
            {
                new
                {
                    videoId,
                    nomeOriginal = "demo.mp4",
                    status = "ExtraindoFrames",
                    motivo = (string?)null,
                    criadoEm,
                    durationSeconds = 1.5,
                    width = 10,
                    height = 20,
                    sizeBytes = 30L,
                    thumbs = new[] { $"/upload/videos/{videoId:D}/thumbs/0" }
                }
            },
            nextCursor = "c1",
            prevCursor = "p1",
            totalCount = 1,
            totalPages = 1,
            limit = 20
        });
        var handler = new StubHandler((_, _) =>
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(payload, Encoding.UTF8, "application/json")
            });
        using var http = CreateClient(handler, "http://upload/");
        var sut = new UploadGateway(http);

        var page = await sut.ListarAsync(
            new ListarVideosFiltro(20, "cur", "criadoEm:desc", "demo", ["Sucesso"]),
            "Bearer tok",
            CancellationToken.None);

        Assert.Single(page.Items);
        Assert.Equal(videoId, page.Items[0].VideoId);
        Assert.Equal("demo.mp4", page.Items[0].NomeOriginal);
        Assert.Null(page.Items[0].Motivo);
        Assert.Equal(1.5, page.Items[0].DurationSeconds);
        Assert.Equal(10, page.Items[0].Width);
        Assert.Equal(20, page.Items[0].Height);
        Assert.Equal(30L, page.Items[0].SizeBytes);
        Assert.Equal("c1", page.NextCursor);
        Assert.Equal("p1", page.PrevCursor);
        Assert.Equal(1, page.TotalCount);
        Assert.Contains("cursor=cur", handler.Paths[0], StringComparison.Ordinal);
        Assert.Contains("nome=demo", handler.Paths[0], StringComparison.Ordinal);
        Assert.Contains("status=Sucesso", handler.Paths[0], StringComparison.Ordinal);
    }

    [Fact]
    public async Task UploadGateway_Listar_OnError_Throws()
    {
        var handler = new StubHandler((_, _) =>
            new HttpResponseMessage(HttpStatusCode.BadGateway)
            {
                Content = new StringContent("err")
            });
        using var http = CreateClient(handler, "http://upload/");
        var sut = new UploadGateway(http);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            sut.ListarAsync(new ListarVideosFiltro(10, null, null, null, []), "t", CancellationToken.None));
    }

    [Fact]
    public async Task UploadGateway_Listar_InvalidPayload_Throws()
    {
        var handler = new StubHandler((_, _) =>
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{}", Encoding.UTF8, "application/json")
            });
        using var http = CreateClient(handler, "http://upload/");
        var sut = new UploadGateway(http);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            sut.ListarAsync(new ListarVideosFiltro(10, null, null, null, []), "t", CancellationToken.None));
    }

    [Fact]
    public async Task UploadGateway_Listar_WithMotivoAndNullMetrics()
    {
        var videoId = Guid.NewGuid();
        var payload = $$"""
            {"items":[{"videoId":"{{videoId:D}}","status":"Falha","motivo":"x","criadoEm":"2026-01-01T00:00:00Z","durationSeconds":null,"width":null,"height":null,"sizeBytes":null,"thumbs":[1,"/t"]}],"nextCursor":null}
            """;
        var handler = new StubHandler((_, _) =>
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(payload, Encoding.UTF8, "application/json")
            });
        using var http = CreateClient(handler, "http://upload/");
        var sut = new UploadGateway(http);

        var page = await sut.ListarAsync(new ListarVideosFiltro(5, null, null, null, []), "t", CancellationToken.None);

        Assert.Equal("x", page.Items[0].Motivo);
        Assert.Null(page.Items[0].DurationSeconds);
        Assert.Null(page.Items[0].Width);
        Assert.Null(page.Items[0].Height);
        Assert.Null(page.Items[0].SizeBytes);
        Assert.Single(page.Items[0].Thumbs);
        Assert.Null(page.NextCursor);
    }

    [Fact]
    public async Task UploadGateway_UploadThumbCancel_Proxy()
    {
        var handler = new StubHandler((_, _) =>
            new HttpResponseMessage(HttpStatusCode.Accepted)
            {
                Content = new ByteArrayContent([1, 2])
            });
        using var http = CreateClient(handler, "http://upload/");
        var sut = new UploadGateway(http);

        var videoId = Guid.NewGuid();
        var upload = await sut.CriarSessaoAsync("a.mp4", "video/mp4", 1024L, "Bearer x", CancellationToken.None);
        var thumb = await sut.GetThumbAsync(videoId, 0, "Bearer x", CancellationToken.None);
        var cancel = await sut.CancelarAsync(videoId, "Bearer x", CancellationToken.None);
        var retomar = await sut.RetomarUploadAsync(videoId, "video/mp4", 2048L, "Bearer x", CancellationToken.None);

        Assert.Equal(202, upload.StatusCode);
        Assert.Equal(202, thumb.StatusCode);
        Assert.Equal(202, cancel.StatusCode);
        Assert.Equal(202, retomar.StatusCode);
        Assert.Contains(
            handler.Paths,
            p => p.Contains($"upload/videos/{videoId:D}/retomada-upload", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ProcessamentoGateway_ProgressoAndZip()
    {
        var videoId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var handler = new StubHandler((request, _) =>
        {
            if (request.RequestUri!.AbsolutePath.Contains("progresso", StringComparison.Ordinal))
            {
                var body = JsonSerializer.Serialize(new
                {
                    videoId,
                    status = "ExtraindoFrames",
                    ultimoFrameProcessado = 4,
                    totalFrames = 10,
                    progressoPercentual = 40.0
                });
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(body, Encoding.UTF8, "application/json")
                };
            }

            var zip = JsonSerializer.Serialize(new { videoId, signedUrl = "https://z" });
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(zip, Encoding.UTF8, "application/json")
            };
        });
        using var http = CreateClient(handler, "http://proc/");
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ServiceAuth:Key"] = "k" })
            .Build();
        var sut = new ProcessamentoGateway(http, config);

        var progresso = await sut.ObterProgressoAsync(videoId, userId, CancellationToken.None);
        var zipDto = await sut.ObterZipAsync(videoId, userId, CancellationToken.None);

        Assert.Equal(4, progresso!.UltimoFrameProcessado);
        Assert.Equal(videoId, zipDto.VideoId);
        Assert.Equal("https://z", zipDto.SignedUrl);
        Assert.Equal(2, handler.ServiceKeys.Count);
        Assert.All(handler.ServiceKeys, k => Assert.Equal("k", k));
    }

    [Fact]
    public async Task ProcessamentoGateway_ProgressoNotFound_ReturnsNull()
    {
        var handler = new StubHandler((_, _) => new HttpResponseMessage(HttpStatusCode.NotFound));
        using var http = CreateClient(handler, "http://proc/");
        var sut = new ProcessamentoGateway(http, new ConfigurationBuilder().Build());

        var result = await sut.ObterProgressoAsync(Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task ProcessamentoGateway_ZipNotFound_Throws()
    {
        var handler = new StubHandler((_, _) => new HttpResponseMessage(HttpStatusCode.NotFound));
        using var http = CreateClient(handler, "http://proc/");
        var sut = new ProcessamentoGateway(http, new ConfigurationBuilder().Build());

        await Assert.ThrowsAsync<DomainNotFoundException>(() =>
            sut.ObterZipAsync(Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task ProcessamentoGateway_ProgressoError_Throws()
    {
        var handler = new StubHandler((_, _) =>
            new HttpResponseMessage(HttpStatusCode.BadGateway)
            {
                Content = new StringContent("boom")
            });
        using var http = CreateClient(handler, "http://proc/");
        var sut = new ProcessamentoGateway(http, new ConfigurationBuilder().Build());

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            sut.ObterProgressoAsync(Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task ProcessamentoGateway_ZipError_ThrowsBusiness()
    {
        var handler = new StubHandler((_, _) =>
            new HttpResponseMessage(HttpStatusCode.BadGateway)
            {
                Content = new StringContent("boom")
            });
        using var http = CreateClient(handler, "http://proc/");
        var sut = new ProcessamentoGateway(http, new ConfigurationBuilder().Build());

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            sut.ObterZipAsync(Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task UploadGateway_CriarSessao_SemMetadados()
    {
        var handler = new StubHandler((_, _) =>
            new HttpResponseMessage(HttpStatusCode.Accepted)
            {
                Content = new ByteArrayContent([])
            });
        using var http = CreateClient(handler, "http://upload/");
        var sut = new UploadGateway(http);

        var result = await sut.CriarSessaoAsync(null, null, null, "tok", CancellationToken.None);

        Assert.Equal(202, result.StatusCode);
    }

    [Fact]
    public async Task UploadGateway_SessaoERetomada_EnviamTamanhoBytes()
    {
        var bodies = new List<string>();
        var handler = new StubHandler((request, _) =>
        {
            using var reader = new StreamReader(request.Content!.ReadAsStream());
            bodies.Add(reader.ReadToEnd());
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent([]) };
        });
        using var http = CreateClient(handler, "http://upload/");
        var sut = new UploadGateway(http);

        await sut.CriarSessaoAsync("a.mp4", "video/mp4", 1024L, "tok", CancellationToken.None);
        await sut.RetomarUploadAsync(Guid.NewGuid(), "video/mp4", 2048L, "tok", CancellationToken.None);

        Assert.Equal(
            """{"nomeOriginal":"a.mp4","contentType":"video/mp4","tamanhoBytes":1024}""",
            bodies[0]);
        Assert.Equal("""{"contentType":"video/mp4","tamanhoBytes":2048}""", bodies[1]);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.UnprocessableEntity)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task UploadGateway_CriarSessao_RepassaErroDoUpload(HttpStatusCode statusCode)
    {
        const string problem = """{"title":"Limite do plano excedido"}""";
        var handler = new StubHandler((_, _) =>
            new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(problem, Encoding.UTF8, "application/problem+json")
            });
        using var http = CreateClient(handler, "http://upload/");
        var sut = new UploadGateway(http);

        var result = await sut.CriarSessaoAsync("a.mp4", "video/mp4", 1024L, "tok", CancellationToken.None);

        Assert.Equal((int)statusCode, result.StatusCode);
        Assert.Equal(problem, Encoding.UTF8.GetString(result.Body));
    }

    private static HttpClient CreateClient(HttpMessageHandler handler, string baseAddress)
    {
        var http = new HttpClient(handler);
        http.BaseAddress = new Uri(baseAddress);
        return http;
    }

    private sealed class StubHandler(
        Func<HttpRequestMessage, CancellationToken, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<string> Paths { get; } = [];

        public List<string> ServiceKeys { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Paths.Add(request.RequestUri?.PathAndQuery ?? string.Empty);
            if (request.Headers.TryGetValues("X-Service-Key", out var values))
            {
                ServiceKeys.AddRange(values);
            }

            return Task.FromResult(respond(request, cancellationToken));
        }
    }
}
