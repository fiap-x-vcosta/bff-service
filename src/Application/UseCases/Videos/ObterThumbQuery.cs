using Application.Abstractions.Clients;
using Application.Models;
using MediatR;

namespace Application.UseCases.Videos;

public sealed record ObterThumbQuery(Guid VideoId, int Index, string BearerToken) : IRequest<ProxyResult>;

public sealed class ObterThumbQueryHandler(IUploadGateway upload)
    : IRequestHandler<ObterThumbQuery, ProxyResult>
{
    public Task<ProxyResult> Handle(ObterThumbQuery request, CancellationToken cancellationToken) =>
        upload.GetThumbAsync(request.VideoId, request.Index, request.BearerToken, cancellationToken);
}
