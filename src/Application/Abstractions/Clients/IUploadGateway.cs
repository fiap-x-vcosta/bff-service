using Application.Models;

namespace Application.Abstractions.Clients;

public interface IUploadGateway
{
    Task<ProxyResult> CriarSessaoAsync(
        string? nomeOriginal,
        string? contentType,
        long? tamanhoBytes,
        string bearerToken,
        CancellationToken cancellationToken);

    Task<VideoListDto> ListarAsync(
        ListarVideosFiltro filtro,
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

    Task<ProxyResult> RetomarUploadAsync(
        Guid videoId,
        string? contentType,
        long? tamanhoBytes,
        string bearerToken,
        CancellationToken cancellationToken);
}
