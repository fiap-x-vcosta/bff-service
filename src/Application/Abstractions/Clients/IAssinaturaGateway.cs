using Application.Models;

namespace Application.Abstractions.Clients;

public interface IAssinaturaGateway
{
    Task<LimitesPlanoDto> ObterLimitesAsync(Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<PlanoDoMesDto>> ListarHistoricoAsync(
        Guid userId,
        int meses,
        CancellationToken cancellationToken);
}
