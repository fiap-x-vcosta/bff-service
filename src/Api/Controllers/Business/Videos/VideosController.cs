using System.Security.Claims;
using Api.Extensions;
using Application.UseCases.Videos;
using BuildingBlocks.Http.Auth;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers.Business.Videos;

[ApiController]
[Authorize(Policy = AuthPolicies.UsuarioJwt)]
[Route("videos")]
public sealed class VideosController(IMediator mediator) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> CriarSessao(
        [FromBody] CriarSessaoUploadRequest? request,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new UploadVideoCommand(
                request?.NomeOriginal,
                request?.ContentType,
                request?.TamanhoBytes,
                GetBearerToken()),
            cancellationToken);

        return ProxyActionResult.From(result);
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] int limit = 20,
        [FromQuery] string? cursor = null,
        [FromQuery] string? sort = null,
        [FromQuery] string? nome = null,
        [FromQuery] string[]? status = null,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(
            new ListarVideosQuery(
                limit,
                cursor,
                sort,
                nome,
                status ?? [],
                GetBearerToken(),
                GetUserId()),
            cancellationToken);
        return Ok(result);
    }

    [HttpGet("{videoId:guid}/progresso")]
    public async Task<IActionResult> Progresso(Guid videoId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new ObterProgressoQuery(videoId, GetUserId()),
            cancellationToken);
        return Ok(result);
    }

    [HttpGet("{videoId:guid}/download")]
    public async Task<IActionResult> Download(Guid videoId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new ObterDownloadQuery(videoId, GetUserId()),
            cancellationToken);
        return Ok(result);
    }

    [HttpGet("{videoId:guid}/thumbs/{index:int}")]
    public async Task<IActionResult> Thumb(Guid videoId, int index, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new ObterThumbQuery(videoId, index, GetBearerToken()),
            cancellationToken);
        return ProxyActionResult.From(result);
    }

    [HttpPost("{videoId:guid}/cancelamento")]
    public async Task<IActionResult> Cancel(Guid videoId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new CancelarVideoCommand(videoId, GetBearerToken()),
            cancellationToken);
        return ProxyActionResult.From(result);
    }

    [HttpPost("{videoId:guid}/retomada-upload")]
    public async Task<IActionResult> RetomarUpload(
        Guid videoId,
        [FromBody] RetomarUploadRequest? request,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new RetomarUploadCommand(
                videoId,
                request?.ContentType,
                request?.TamanhoBytes,
                GetBearerToken()),
            cancellationToken);
        return ProxyActionResult.From(result);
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

    private string GetBearerToken()
    {
        var header = Request.Headers.Authorization.ToString();
        return string.IsNullOrWhiteSpace(header) ? string.Empty : header;
    }
}
