using Application.Abstractions.Clients;
using Application.Models;
using MediatR;

namespace Application.UseCases.Videos;

public sealed record UploadVideoCommand(
    Stream FileStream,
    string FileName,
    string ContentType,
    string BearerToken) : IRequest<ProxyResult>;

public sealed class UploadVideoCommandHandler(IUploadGateway upload)
    : IRequestHandler<UploadVideoCommand, ProxyResult>
{
    public Task<ProxyResult> Handle(UploadVideoCommand request, CancellationToken cancellationToken) =>
        upload.UploadAsync(
            request.FileStream,
            request.FileName,
            request.ContentType,
            request.BearerToken,
            cancellationToken);
}
