using Application.Abstractions.Clients;
using Application.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Clients;

public sealed class AssinaturaGateway(
    HttpClient http,
    IConfiguration configuration,
    ILogger<AssinaturaGateway> logger) : IAssinaturaGateway
{
    public Task<LimitesPlanoDto> ObterLimitesAsync(Guid userId, CancellationToken cancellationToken) =>
        SystemApiReader.GetAsync(
            http,
            configuration,
            logger,
            $"system/assinatura/limites/{userId:D}",
            static root => new LimitesPlanoDto(
                root.GetRequiredString("plano"),
                root.GetProperty("maxVideoMb").GetInt32(),
                root.GetProperty("maxUploadMbMes").GetInt32()),
            cancellationToken);

    public Task<IReadOnlyList<PlanoDoMesDto>> ListarHistoricoAsync(
        Guid userId,
        int meses,
        CancellationToken cancellationToken) =>
        SystemApiReader.GetAsync<IReadOnlyList<PlanoDoMesDto>>(
            http,
            configuration,
            logger,
            $"system/assinatura/historico/{userId:D}?meses={meses}",
            static root => root.GetProperty("meses")
                .EnumerateArray()
                .Select(m => new PlanoDoMesDto(
                    m.GetRequiredString("mes"),
                    m.GetRequiredString("plano"),
                    m.GetProperty("maxUploadMbMes").GetInt32()))
                .ToArray(),
            cancellationToken);
}
