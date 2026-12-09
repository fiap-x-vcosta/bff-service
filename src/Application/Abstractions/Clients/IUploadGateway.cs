using Application.Models;

namespace Application.Abstractions.Clients;

public interface IUploadGateway
{
    Task<ProxyResult> UploadAsync(
        Stream fileStream,
        string fileName,
        string contentType,
        string bearerToken,
        CancellationToken cancellationToken);

    Task<VideoListDto> ListarAsync(
        int limit,
        string? cursor,
        string bearerToken,
        CancellationToken cancellationToken);

    Task<ProxyResult> GetThumbAsync(
        Guid videoId,
        int index,
        string bearerToken,
        CancellationToken cancellationToken);

    Task<ProxyResult> CancelarAsync(
        Guid videoId,
        string bearerToken,
        CancellationToken cancellationToken);
}
