using System.Net;
using System.Text.Json;
using Application.Abstractions.Caching;
using Application.Abstractions.Clients;
using Application.Models;
using Application.Observability;
using Application.Options;
using Application.Services;
using Microsoft.Extensions.Logging;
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
        var dto = new ProgressoDto(videoId, "ExtraindoFrames", 3, 10, 30);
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
        var dto = new ProgressoDto(videoId, "ExtraindoFrames", 5, 10, 50);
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
        var dto = new ProgressoDto(videoId, "ExtraindoFrames", 1, 2, 50);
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

    [Fact]
    public async Task GetAsync_InvalidCache_LogsWithVideoIdAndEventNameScope()
    {
        var userId = Guid.NewGuid();
        var videoId = Guid.NewGuid();
        var cache = new Mock<IProgressCache>();
        cache.Setup(c => c.GetAsync(userId, videoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync("{not-json");
        var gateway = new Mock<IProcessamentoGateway>();
        gateway.Setup(g => g.ObterProgressoAsync(videoId, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ProgressoDto?)null);
        var logger = new CapturingLogger();

        var sut = CreateSut(cache.Object, gateway.Object, logger);

        await sut.GetAsync(userId, videoId, CancellationToken.None);

        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Equal(BffEventNames.ProgressoCacheInvalido, entry.Scope["eventName"]);
        Assert.Equal(videoId, entry.Scope["videoId"]);
        Assert.DoesNotContain(videoId.ToString(), entry.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetAsync_DownstreamFailure_LogsWithVideoIdAndEventNameScope()
    {
        var userId = Guid.NewGuid();
        var videoId = Guid.NewGuid();
        var cache = new Mock<IProgressCache>();
        cache.Setup(c => c.GetAsync(userId, videoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);
        var gateway = new Mock<IProcessamentoGateway>();
        gateway.Setup(g => g.ObterProgressoAsync(videoId, userId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("down", null, HttpStatusCode.ServiceUnavailable));
        var logger = new CapturingLogger();

        var sut = CreateSut(cache.Object, gateway.Object, logger);

        await sut.GetAsync(userId, videoId, CancellationToken.None);

        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Equal(BffEventNames.ProgressoUpstreamFalhou, entry.Scope["eventName"]);
        Assert.Equal(videoId, entry.Scope["videoId"]);
    }

    private static ProgressoReader CreateSut(
        IProgressCache cache,
        IProcessamentoGateway gateway,
        ILogger<ProgressoReader>? logger = null) =>
        new(
            cache,
            gateway,
            Microsoft.Extensions.Options.Options.Create(new ProgressCacheOptions { TtlSeconds = 3 }),
            logger ?? NullLogger<ProgressoReader>.Instance);

    private sealed record LogEntry(LogLevel Level, string Message, IReadOnlyDictionary<string, object> Scope);

    private sealed class CapturingLogger : ILogger<ProgressoReader>
    {
        private IReadOnlyDictionary<string, object>? _scope;

        public List<LogEntry> Entries { get; } = [];

        public IDisposable BeginScope<TState>(TState state)
            where TState : notnull
        {
            _scope = (state as IEnumerable<KeyValuePair<string, object>>)?
                .ToDictionary(p => p.Key, p => p.Value);
            return new ScopeReset(() => _scope = null);
        }

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            Entries.Add(new LogEntry(
                logLevel,
                formatter(state, exception),
                _scope ?? new Dictionary<string, object>()));

        private sealed class ScopeReset(Action reset) : IDisposable
        {
            public void Dispose() => reset();
        }
    }
}
