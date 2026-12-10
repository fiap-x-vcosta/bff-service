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
    public async Task Upload_WithoutFile_ReturnsBadRequest()
    {
        var sut = CreateSut(new Mock<IMediator>().Object);
        var result = await sut.Upload(null, CancellationToken.None);
        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task Upload_WithFile_SendsCommand()
    {
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<UploadVideoCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProxyResult(202, "application/json", "{}"u8.ToArray()));
        var sut = CreateSut(mediator.Object, withBearer: true);
        var file = new FormFile(new MemoryStream([1, 2, 3]), 0, 3, "arquivo", "a.mp4")
        {
            Headers = new HeaderDictionary(),
            ContentType = "video/mp4"
        };

        var result = await sut.Upload(file, CancellationToken.None);

        Assert.NotNull(result);
        mediator.Verify(m => m.Send(It.IsAny<UploadVideoCommand>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ListProgressoDownloadThumbCancel_Delegate()
    {
        var videoId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<ListarVideosQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VideoListDto([], null));
        mediator.Setup(m => m.Send(It.IsAny<ObterProgressoQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProgressoDto(videoId, "Processando", 1, 2, 50));
        mediator.Setup(m => m.Send(It.IsAny<ObterDownloadQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DownloadDto(videoId, "https://z"));
        mediator.Setup(m => m.Send(It.IsAny<ObterThumbQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProxyResult(200, "image/jpeg", [1]));
        mediator.Setup(m => m.Send(It.IsAny<CancelarVideoCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProxyResult(202, null, []));

        var sut = CreateSut(mediator.Object, withBearer: true, userId: userId);

        Assert.IsType<OkObjectResult>(await sut.List(20, null, CancellationToken.None));
        Assert.IsType<OkObjectResult>(await sut.Progresso(videoId, CancellationToken.None));
        Assert.IsType<OkObjectResult>(await sut.Download(videoId, CancellationToken.None));
        Assert.NotNull(await sut.Thumb(videoId, 0, CancellationToken.None));
        Assert.NotNull(await sut.Cancel(videoId, CancellationToken.None));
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
