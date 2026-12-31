using System.Security.Claims;
using Api.Controllers.Business.MeuPlano;
using Application.Models;
using Application.UseCases.MeuPlano;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace UnitTests.Api;

public sealed class MeuPlanoControllerTests
{
    [Theory]
    [InlineData("sub")]
    [InlineData(ClaimTypes.NameIdentifier)]
    public async Task Get_UsaOUsuarioDoToken(string claim)
    {
        // Arrange
        var userId = Guid.NewGuid();
        var esperado = new MeuPlanoDto("minimo", 500, 2048, []);
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(new ObterMeuPlanoQuery(userId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(esperado);

        // Act
        var result = await CriarController(mediator.Object, new Claim(claim, userId.ToString("D")))
            .Get(CancellationToken.None);

        // Assert
        Assert.Same(esperado, Assert.IsType<OkObjectResult>(result).Value);
    }

    [Fact]
    public async Task Get_SemSubject_Lanca()
    {
        // Arrange / Act / Assert
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            CriarController(Mock.Of<IMediator>()).Get(CancellationToken.None));
    }

    private static MeuPlanoController CriarController(IMediator mediator, params Claim[] claims) =>
        new(mediator)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(claims, "test"))
                }
            }
        };
}
