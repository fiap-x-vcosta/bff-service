using Application.Abstractions.Clients;
using Application.Models;
using MediatR;

namespace Application.UseCases.MeuPlano;

public sealed record ObterMeuPlanoQuery(Guid UserId) : IRequest<MeuPlanoDto>;

public sealed class ObterMeuPlanoQueryHandler(IAssinaturaGateway assinatura, IUsoUploadGateway usoUpload)
    : IRequestHandler<ObterMeuPlanoQuery, MeuPlanoDto>
{
    public const int MesesHistorico = 12;

    public async Task<MeuPlanoDto> Handle(ObterMeuPlanoQuery request, CancellationToken cancellationToken)
    {
        var limitesTask = assinatura.ObterLimitesAsync(request.UserId, cancellationToken);
        var historicoTask = assinatura.ListarHistoricoAsync(request.UserId, MesesHistorico, cancellationToken);
        var usoTask = usoUpload.ListarUsoMensalAsync(request.UserId, MesesHistorico, cancellationToken);
        await Task.WhenAll(limitesTask, historicoTask, usoTask);

        var limites = await limitesTask;
        var bytesPorMes = (await usoTask).ToDictionary(u => u.Mes, u => u.BytesEnviados, StringComparer.Ordinal);
        var meses = (await historicoTask)
            .Select(m => new MeuPlanoMesDto(
                m.Mes,
                m.Plano,
                m.MaxUploadMbMes,
                bytesPorMes.GetValueOrDefault(m.Mes)))
            .ToArray();

        return new MeuPlanoDto(limites.Plano, limites.MaxVideoMb, limites.MaxUploadMbMes, meses);
    }
}
