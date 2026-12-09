using System.Text;
using Api.Controllers.Business.Auth;
using Application.Models;
using Application.UseCases.Auth;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace UnitTests.Api;

public sealed class AuthControllerTests
{
    [Fact]
    public async Task Registro_ProxiesBody()
    {
        var mediator = new Mock<IMediator>();
        var expected = new ProxyResult(201, "application/json", "{}"u8.ToArray());
        mediator.Setup(m => m.Send(It.IsAny<ProxyRegistroCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);
        var sut = new AuthController(mediator.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    Request = { Body = new MemoryStream(Encoding.UTF8.GetBytes("{\"a\":1}")) }
                }
            }
        };

        var result = await sut.Registro(CancellationToken.None);

        Assert.NotNull(result);
        mediator.Verify(m => m.Send(
            It.Is<ProxyRegistroCommand>(c => c.JsonBody.Contains("a", StringComparison.Ordinal)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task LoginAndJwks_Delegate()
    {
        var mediator = new Mock<IMediator>();
        var expected = new ProxyResult(200, "application/json", "[]"u8.ToArray());
        mediator.Setup(m => m.Send(It.IsAny<ProxyLoginCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);
        mediator.Setup(m => m.Send(It.IsAny<ProxyJwksQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);
        var sut = new AuthController(mediator.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    Request = { Body = new MemoryStream("{}"u8.ToArray()) }
                }
            }
        };

        Assert.NotNull(await sut.Login(CancellationToken.None));
        Assert.NotNull(await sut.Jwks(CancellationToken.None));
    }
}
