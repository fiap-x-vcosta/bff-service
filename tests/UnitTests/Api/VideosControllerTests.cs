using System.Security.Claims;
using Api.Controllers.Business.Videos;
using Application.Models;
using Application.UseCases.Videos;
using BuildingBlocks.Http.Auth;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace UnitTests.Api;

public sealed class VideosControllerTests
{
    [Fact]
    public async Task CriarSessao_SendsCommand()
    {
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<UploadVideoCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProxyResult(202, "application/json", "{}"u8.ToArray()));
        var sut = CreateSut(mediator.Object, withBearer: true);

        var result = await sut.CriarSessao(
            new CriarSessaoUploadRequest { NomeOriginal = "a.mp4", ContentType = "video/mp4", TamanhoBytes = 1024 },
            CancellationToken.None);

        Assert.NotNull(result);
        mediator.Verify(m => m.Send(
            It.Is<UploadVideoCommand>(c =>
                c.NomeOriginal == "a.mp4" && c.ContentType == "video/mp4" && c.TamanhoBytes == 1024),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ListProgressoDownloadThumbCancel_Delegate()
    {
        var videoId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<ListarVideosQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VideoListDto([], null, null, 0, 0, 20));
        mediator.Setup(m => m.Send(It.IsAny<ObterProgressoQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProgressoDto(videoId, "ExtraindoFrames", 1, 2, 50));
        mediator.Setup(m => m.Send(It.IsAny<ObterDownloadQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DownloadDto(videoId, "https://z"));
        mediator.Setup(m => m.Send(It.IsAny<ObterThumbQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProxyResult(200, "image/jpeg", [1]));
        mediator.Setup(m => m.Send(It.IsAny<CancelarVideoCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProxyResult(202, null, []));
        mediator.Setup(m => m.Send(It.IsAny<RetomarUploadCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProxyResult(200, "application/json", "{}"u8.ToArray()));

        var sut = CreateSut(mediator.Object, withBearer: true, userId: userId);

        Assert.IsType<OkObjectResult>(await sut.List(20, null, null, null, null, CancellationToken.None));
        Assert.IsType<OkObjectResult>(await sut.Progresso(videoId, CancellationToken.None));
        Assert.IsType<OkObjectResult>(await sut.Download(videoId, CancellationToken.None));
        Assert.NotNull(await sut.Thumb(videoId, 0, CancellationToken.None));
        Assert.NotNull(await sut.Cancel(videoId, CancellationToken.None));
        Assert.NotNull(await sut.RetomarUpload(
            videoId,
            new RetomarUploadRequest { ContentType = "video/mp4", TamanhoBytes = 2048 },
            CancellationToken.None));
        mediator.Verify(m => m.Send(
            It.Is<RetomarUploadCommand>(c =>
                c.VideoId == videoId
                && c.ContentType == "video/mp4"
                && c.TamanhoBytes == 2048
                && c.BearerToken == "Bearer tok"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RetomarUpload_NullBody_SendsNulls()
    {
        var videoId = Guid.NewGuid();
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<RetomarUploadCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProxyResult(200, "application/json", "{}"u8.ToArray()));
        var sut = CreateSut(mediator.Object, withBearer: true);

        Assert.NotNull(await sut.RetomarUpload(videoId, null, CancellationToken.None));
        mediator.Verify(m => m.Send(
            It.Is<RetomarUploadCommand>(c => c.VideoId == videoId && c.ContentType == null && c.TamanhoBytes == null),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Download_WithoutSub_ThrowsUnauthorized()
    {
        var sut = CreateSut(new Mock<IMediator>().Object, withBearer: true, userId: null);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            sut.Download(Guid.NewGuid(), CancellationToken.None));
    }

    private static VideosController CreateSut(
        IMediator mediator,
        bool withBearer = false,
        Guid? userId = null)
    {
        var http = new DefaultHttpContext();
        if (withBearer)
        {
            http.Request.Headers.Authorization = "Bearer tok";
        }

        if (userId is not null)
        {
            http.User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(UsuarioJwtClaims.Sub, userId.Value.ToString("D"))
            ], "test"));
        }
        else if (withBearer)
        {
            http.User = new ClaimsPrincipal(new ClaimsIdentity([], "test"));
        }

        return new VideosController(mediator)
        {
            ControllerContext = new ControllerContext { HttpContext = http }
        };
    }
}
