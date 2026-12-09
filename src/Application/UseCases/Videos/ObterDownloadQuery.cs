using Application.Abstractions.Clients;
using Application.Models;
using MediatR;

namespace Application.UseCases.Videos;

public sealed record ObterDownloadQuery(Guid VideoId, Guid UserId) : IRequest<DownloadDto>;

public sealed class ObterDownloadQueryHandler(IProcessamentoGateway processamento)
    : IRequestHandler<ObterDownloadQuery, DownloadDto>
{
    public Task<DownloadDto> Handle(ObterDownloadQuery request, CancellationToken cancellationToken) =>
        processamento.ObterZipAsync(request.VideoId, request.UserId, cancellationToken);
}
