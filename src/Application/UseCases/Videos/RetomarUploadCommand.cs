using Application.Abstractions.Clients;
using Application.Models;
using MediatR;

namespace Application.UseCases.Videos;

public sealed record RetomarUploadCommand(
    Guid VideoId,
    string? ContentType,
    long? TamanhoBytes,
    string BearerToken) : IRequest<ProxyResult>;

public sealed class RetomarUploadCommandHandler(IUploadGateway upload)
    : IRequestHandler<RetomarUploadCommand, ProxyResult>
{
    public Task<ProxyResult> Handle(RetomarUploadCommand request, CancellationToken cancellationToken) =>
        upload.RetomarUploadAsync(
            request.VideoId,
            request.ContentType,
            request.TamanhoBytes,
            request.BearerToken,
            cancellationToken);
}
