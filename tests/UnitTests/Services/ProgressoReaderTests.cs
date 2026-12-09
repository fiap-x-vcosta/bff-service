using System.Net;
using System.Text.Json;
using Application.Abstractions.Caching;
using Application.Abstractions.Clients;
using Application.Models;
using Application.Options;
using Application.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace UnitTests.Services;

public sealed class ProgressoReaderTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task GetAsync_CacheHit_ReturnsCached()
    {
        var userId = Guid.NewGuid();
        var videoId = Guid.NewGuid();
        var dto = new ProgressoDto(videoId, "Processando", 3, 10, 30);
        var cache = new Mock<IProgressCache>();
        cache.Setup(c => c.GetAsync(userId, videoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(JsonSerializer.Serialize(dto, JsonOptions));
        var gateway = new Mock<IProcessamentoGateway>(MockBehavior.Strict);

        var sut = CreateSut(cache.Object, gateway.Object);

        var result = await sut.GetAsync(userId, videoId, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(3, result.UltimoFrameProcessado);
        gateway.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetAsync_CacheMiss_FetchesAndCaches()
    {
        var userId = Guid.NewGuid();
        var videoId = Guid.NewGuid();
        var dto = new ProgressoDto(videoId, "Processando", 5, 10, 50);
        var cache = new Mock<IProgressCache>();
        cache.Setup(c => c.GetAsync(userId, videoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);
        cache.Setup(c => c.SetAsync(userId, videoId, It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var gateway = new Mock<IProcessamentoGateway>();
        gateway.Setup(g => g.ObterProgressoAsync(videoId, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(dto);

        var sut = CreateSut(cache.Object, gateway.Object);

        var result = await sut.GetAsync(userId, videoId, CancellationToken.None);

        Assert.Equal(50, result!.ProgressoPercentual);
        cache.Verify(
            c => c.SetAsync(userId, videoId, It.IsAny<string>(), TimeSpan.FromSeconds(3), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetAsync_DownstreamFailure_ReturnsNull()
    {
        var userId = Guid.NewGuid();
        var videoId = Guid.NewGuid();
        var cache = new Mock<IProgressCache>();
        cache.Setup(c => c.GetAsync(userId, videoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);
        var gateway = new Mock<IProcessamentoGateway>();
        gateway.Setup(g => g.ObterProgressoAsync(videoId, userId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("down", null, HttpStatusCode.ServiceUnavailable));

        var sut = CreateSut(cache.Object, gateway.Object);

        var result = await sut.GetAsync(userId, videoId, CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetAsync_InvalidCache_FallsBackToGateway()
    {
        var userId = Guid.NewGuid();
        var videoId = Guid.NewGuid();
        var dto = new ProgressoDto(videoId, "Processando", 1, 2, 50);
        var cache = new Mock<IProgressCache>();
        cache.Setup(c => c.GetAsync(userId, videoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync("{not-json");
        cache.Setup(c => c.SetAsync(userId, videoId, It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var gateway = new Mock<IProcessamentoGateway>();
        gateway.Setup(g => g.ObterProgressoAsync(videoId, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(dto);

        var sut = CreateSut(cache.Object, gateway.Object);

        var result = await sut.GetAsync(userId, videoId, CancellationToken.None);

        Assert.Equal(1, result!.UltimoFrameProcessado);
    }

    [Fact]
    public async Task GetAsync_GatewayReturnsNull_DoesNotCache()
    {
        var userId = Guid.NewGuid();
        var videoId = Guid.NewGuid();
        var cache = new Mock<IProgressCache>();
        cache.Setup(c => c.GetAsync(userId, videoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);
        var gateway = new Mock<IProcessamentoGateway>();
        gateway.Setup(g => g.ObterProgressoAsync(videoId, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ProgressoDto?)null);

        var sut = CreateSut(cache.Object, gateway.Object);

        Assert.Null(await sut.GetAsync(userId, videoId, CancellationToken.None));
        cache.Verify(
            c => c.SetAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task GetAsync_Canceled_Propagates()
    {
        var userId = Guid.NewGuid();
        var videoId = Guid.NewGuid();
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var cache = new Mock<IProgressCache>();
        cache.Setup(c => c.GetAsync(userId, videoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);
        var gateway = new Mock<IProcessamentoGateway>();
        gateway.Setup(g => g.ObterProgressoAsync(videoId, userId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException(cts.Token));

        var sut = CreateSut(cache.Object, gateway.Object);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            sut.GetAsync(userId, videoId, cts.Token));
    }

    private static ProgressoReader CreateSut(IProgressCache cache, IProcessamentoGateway gateway) =>
        new(
            cache,
            gateway,
            Microsoft.Extensions.Options.Options.Create(new ProgressCacheOptions { TtlSeconds = 3 }),
            NullLogger<ProgressoReader>.Instance);
}
