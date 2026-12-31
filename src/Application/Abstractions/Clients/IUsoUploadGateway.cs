using Application.Models;

namespace Application.Abstractions.Clients;

public interface IUsoUploadGateway
{
    Task<IReadOnlyList<UsoDoMesDto>> ListarUsoMensalAsync(
        Guid userId,
        int meses,
        CancellationToken cancellationToken);
}
