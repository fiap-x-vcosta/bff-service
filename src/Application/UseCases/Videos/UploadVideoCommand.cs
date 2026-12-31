using Application.Abstractions.Clients;
using Application.Models;
using MediatR;

namespace Application.UseCases.Videos;

public sealed record UploadVideoCommand(
    string? NomeOriginal,
    string? ContentType,
    long? TamanhoBytes,
    string BearerToken) : IRequest<ProxyResult>;

public sealed class UploadVideoCommandHandler(IUploadGateway upload)
    : IRequestHandler<UploadVideoCommand, ProxyResult>
{
    public Task<ProxyResult> Handle(UploadVideoCommand request, CancellationToken cancellationToken) =>
        upload.CriarSessaoAsync(
            request.NomeOriginal,
            request.ContentType,
            request.TamanhoBytes,
            request.BearerToken,
            cancellationToken);
}
