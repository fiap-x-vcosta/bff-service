using Application.Abstractions.Clients;
using Application.Models;
using MediatR;

namespace Application.UseCases.Videos;

public sealed record CancelarVideoCommand(Guid VideoId, string BearerToken) : IRequest<ProxyResult>;

public sealed class CancelarVideoCommandHandler(IUploadGateway upload)
    : IRequestHandler<CancelarVideoCommand, ProxyResult>
{
    public Task<ProxyResult> Handle(CancelarVideoCommand request, CancellationToken cancellationToken) =>
        upload.CancelarAsync(request.VideoId, request.BearerToken, cancellationToken);
}
