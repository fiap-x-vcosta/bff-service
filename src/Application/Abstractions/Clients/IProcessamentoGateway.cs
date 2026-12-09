using Application.Models;

namespace Application.Abstractions.Clients;

public interface IProcessamentoGateway
{
    Task<ProgressoDto?> ObterProgressoAsync(Guid videoId, CancellationToken cancellationToken);

    Task<DownloadDto> ObterZipAsync(Guid videoId, Guid userId, CancellationToken cancellationToken);
}
