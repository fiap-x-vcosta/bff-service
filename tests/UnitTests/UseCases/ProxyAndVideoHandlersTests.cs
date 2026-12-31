using Application.Abstractions.Clients;
using Application.Abstractions.Progresso;
using Application.Models;
using Application.UseCases.Auth;
using Application.UseCases.Videos;
using Domain.Exceptions;
using Moq;

namespace UnitTests.UseCases;

public sealed class ProxyAndVideoHandlersTests
{
    [Fact]
    public async Task AuthHandlers_DelegateToGateway()
    {
        var expected = new ProxyResult(200, "application/json", "{}"u8.ToArray());
        var gateway = new Mock<IAutenticacaoGateway>();
        gateway.Setup(g => g.RegistrarAsync("{}", It.IsAny<CancellationToken>())).ReturnsAsync(expected);
        gateway.Setup(g => g.LoginAsync("{}", It.IsAny<CancellationToken>())).ReturnsAsync(expected);
        gateway.Setup(g => g.GetJwksAsync(It.IsAny<CancellationToken>())).ReturnsAsync(expected);

        Assert.Same(expected, await new ProxyRegistroCommandHandler(gateway.Object)
            .Handle(new ProxyRegistroCommand("{}"), CancellationToken.None));
        Assert.Same(expected, await new ProxyLoginCommandHandler(gateway.Object)
            .Handle(new ProxyLoginCommand("{}"), CancellationToken.None));
        Assert.Same(expected, await new ProxyJwksQueryHandler(gateway.Object)
            .Handle(new ProxyJwksQuery(), CancellationToken.None));
    }

    [Fact]
    public async Task UploadThumbCancel_DelegateToUpload()
    {
        var expected = new ProxyResult(202, null, []);
        var upload = new Mock<IUploadGateway>();
        upload.Setup(u => u.CriarSessaoAsync(
                "a.mp4",
                "video/mp4",
                1024L,
                "Bearer t",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);
        var videoId = Guid.NewGuid();
        upload.Setup(u => u.GetThumbAsync(videoId, 0, "Bearer t", It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);
        upload.Setup(u => u.CancelarAsync(videoId, "Bearer t", It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);
        upload.Setup(u => u.RetomarUploadAsync(videoId, "video/mp4", 2048L, "Bearer t", It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        Assert.Same(
            expected,
            await new UploadVideoCommandHandler(upload.Object)
                .Handle(new UploadVideoCommand("a.mp4", "video/mp4", 1024L, "Bearer t"), CancellationToken.None));
        Assert.Same(
            expected,
            await new ObterThumbQueryHandler(upload.Object)
                .Handle(new ObterThumbQuery(videoId, 0, "Bearer t"), CancellationToken.None));
        Assert.Same(
            expected,
            await new CancelarVideoCommandHandler(upload.Object)
                .Handle(new CancelarVideoCommand(videoId, "Bearer t"), CancellationToken.None));
        Assert.Same(
            expected,
            await new RetomarUploadCommandHandler(upload.Object)
                .Handle(new RetomarUploadCommand(videoId, "video/mp4", 2048L, "Bearer t"), CancellationToken.None));
    }

    [Fact]
    public async Task ObterProgresso_WhenNull_ThrowsNotFound()
    {
        var reader = new Mock<IProgressoReader>();
        reader.Setup(r => r.GetAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ProgressoDto?)null);

        await Assert.ThrowsAsync<DomainNotFoundException>(() =>
            new ObterProgressoQueryHandler(reader.Object)
                .Handle(new ObterProgressoQuery(Guid.NewGuid(), Guid.NewGuid()), CancellationToken.None));
    }

    [Fact]
    public async Task ObterProgresso_WhenFound_ReturnsDto()
    {
        var videoId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var dto = new ProgressoDto(videoId, "ExtraindoFrames", 1, 2, 50);
        var reader = new Mock<IProgressoReader>();
        reader.Setup(r => r.GetAsync(userId, videoId, It.IsAny<CancellationToken>())).ReturnsAsync(dto);

        var result = await new ObterProgressoQueryHandler(reader.Object)
            .Handle(new ObterProgressoQuery(videoId, userId), CancellationToken.None);

        Assert.Equal(dto, result);
    }

    [Fact]
    public async Task ObterDownload_DelegatesToProcessamento()
    {
        var videoId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var dto = new DownloadDto(videoId, "https://signed");
        var gateway = new Mock<IProcessamentoGateway>();
        gateway.Setup(g => g.ObterZipAsync(videoId, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(dto);

        var result = await new ObterDownloadQueryHandler(gateway.Object)
            .Handle(new ObterDownloadQuery(videoId, userId), CancellationToken.None);

        Assert.Equal(dto, result);
        Assert.Equal(videoId, result.VideoId);
        Assert.Equal("https://signed", result.SignedUrl);
    }
}
