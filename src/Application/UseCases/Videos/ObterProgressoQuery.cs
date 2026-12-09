using Application.Abstractions.Progresso;
using Application.Models;
using Domain.Exceptions;
using MediatR;

namespace Application.UseCases.Videos;

public sealed record ObterProgressoQuery(Guid VideoId, Guid UserId) : IRequest<ProgressoDto>;

public sealed class ObterProgressoQueryHandler(IProgressoReader progressoReader)
    : IRequestHandler<ObterProgressoQuery, ProgressoDto>
{
    public async Task<ProgressoDto> Handle(ObterProgressoQuery request, CancellationToken cancellationToken)
    {
        var progresso = await progressoReader.GetAsync(request.UserId, request.VideoId, cancellationToken);
        if (progresso is null)
        {
            throw new DomainNotFoundException($"Progresso indisponível para o vídeo {request.VideoId:D}.");
        }

        return progresso;
    }
}
