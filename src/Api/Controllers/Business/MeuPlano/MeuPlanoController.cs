using System.Security.Claims;
using Application.UseCases.MeuPlano;
using BuildingBlocks.Http.Auth;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers.Business.MeuPlano;

[ApiController]
[Authorize(Policy = AuthPolicies.UsuarioJwt)]
[Route("meu-plano")]
public sealed class MeuPlanoController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new ObterMeuPlanoQuery(GetUserId()), cancellationToken);
        return Ok(result);
    }

    private Guid GetUserId()
    {
        var sub = User.FindFirstValue(UsuarioJwtClaims.Sub)
            ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(sub, out var userId))
        {
            throw new UnauthorizedAccessException("Token sem subject válido.");
        }

        return userId;
    }
}
