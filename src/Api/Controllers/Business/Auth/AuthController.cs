using Api.Extensions;
using Application.UseCases.Auth;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers.Business.Auth;

[ApiController]
[AllowAnonymous]
[Route("")]
public sealed class AuthController(IMediator mediator) : ControllerBase
{
    [HttpPost("auth/registro")]
    public async Task<IActionResult> Registro(CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body);
        var body = await reader.ReadToEndAsync(cancellationToken);
        var result = await mediator.Send(new ProxyRegistroCommand(body), cancellationToken);
        return ProxyActionResult.From(result);
    }

    [HttpPost("auth/login")]
    public async Task<IActionResult> Login(CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body);
        var body = await reader.ReadToEndAsync(cancellationToken);
        var result = await mediator.Send(new ProxyLoginCommand(body), cancellationToken);
        return ProxyActionResult.From(result);
    }

    [HttpGet(".well-known/jwks.json")]
    public async Task<IActionResult> Jwks(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new ProxyJwksQuery(), cancellationToken);
        return ProxyActionResult.From(result);
    }
}
