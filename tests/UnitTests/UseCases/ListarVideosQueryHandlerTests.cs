using Application.Abstractions.Clients;
using Application.Abstractions.Progresso;
using Application.Models;
using Application.UseCases.Videos;
using Moq;

namespace UnitTests.UseCases;

public sealed class ListarVideosQueryHandlerTests
{
    [Fact]
    public async Task Handle_EnrichesExtraindoFrames_AndRewritesThumbs()
    {
        var videoId = Guid.NewGuid();
        var upload = new Mock<IUploadGateway>();
        upload.Setup(u => u.ListarAsync(
                It.IsAny<ListarVideosFiltro>(),
                "Bearer t",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VideoListDto(
                [
                    new VideoListItemDto(
                        videoId,
                        "demo.mp4",
                        "ExtraindoFrames",
                        null,
                        DateTime.UtcNow,
                        1,
                        2,
                        3,
                        4,
                        [$"/upload/videos/{videoId:D}/thumbs/0"],
                        null)
                ],
                null,
                null,
                1,
                1,
                20));

        var userId = Guid.NewGuid();
        var progresso = new ProgressoDto(videoId, "ExtraindoFrames", 2, 10, 20);
        var reader = new Mock<IProgressoReader>();
        reader.Setup(r => r.GetAsync(userId, videoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(progresso);

        var sut = new ListarVideosQueryHandler(upload.Object, reader.Object);

        var result = await sut.Handle(
            new ListarVideosQuery(20, null, null, null, [], "Bearer t", userId),
            CancellationToken.None);

        Assert.Single(result.Items);
        Assert.Equal("demo.mp4", result.Items[0].NomeOriginal);
        Assert.Equal(progresso, result.Items[0].Progresso);
        Assert.Equal($"/bff/videos/{videoId:D}/thumbs/0", result.Items[0].Thumbs[0]);
        Assert.Null(result.Items[0].Motivo);
        Assert.Equal(1, result.Items[0].DurationSeconds);
        Assert.Equal(2, result.Items[0].Width);
        Assert.Equal(3, result.Items[0].Height);
        Assert.Equal(4, result.Items[0].SizeBytes);
        Assert.True(result.Items[0].CriadoEm <= DateTime.UtcNow);
    }

    [Fact]
    public async Task Handle_CriandoZip_NaoConsultaProgresso()
    {
        var videoId = Guid.NewGuid();
        var upload = new Mock<IUploadGateway>();
        upload.Setup(u => u.ListarAsync(
                It.IsAny<ListarVideosFiltro>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VideoListDto(
                [
                    new VideoListItemDto(
                        videoId,
                        null,
                        "CriandoZip",
                        null,
                        DateTime.UtcNow,
                        null,
                        null,
                        null,
                        null,
                        [],
                        null)
                ],
                null,
                null,
                1,
                1,
                10));

        var reader = new Mock<IProgressoReader>(MockBehavior.Strict);
        var sut = new ListarVideosQueryHandler(upload.Object, reader.Object);

        var result = await sut.Handle(
            new ListarVideosQuery(10, null, null, null, [], "t", Guid.NewGuid()),
            CancellationToken.None);

        Assert.Null(result.Items[0].Progresso);
    }

    [Fact]
    public async Task Handle_PartialFailure_KeepsProgressoNull()
    {
        var videoId = Guid.NewGuid();
        var upload = new Mock<IUploadGateway>();
        upload.Setup(u => u.ListarAsync(
                It.IsAny<ListarVideosFiltro>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VideoListDto(
                [
                    new VideoListItemDto(
                        videoId,
                        null,
                        "ExtraindoFrames",
                        null,
                        DateTime.UtcNow,
                        null,
                        null,
                        null,
                        null,
                        [],
                        null)
                ],
                "next",
                "prev",
                11,
                2,
                10));

        var userId = Guid.NewGuid();
        var reader = new Mock<IProgressoReader>();
        reader.Setup(r => r.GetAsync(userId, videoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ProgressoDto?)null);

        var sut = new ListarVideosQueryHandler(upload.Object, reader.Object);

        var result = await sut.Handle(
            new ListarVideosQuery(10, null, null, null, [], "t", userId),
            CancellationToken.None);

        Assert.Null(result.Items[0].Progresso);
        Assert.Equal("next", result.NextCursor);
    }

    [Fact]
    public void RewriteThumbPath_LeavesNonUploadPaths()
    {
        Assert.Equal("/other", ListarVideosQueryHandler.RewriteThumbPath("/other"));
    }
}
