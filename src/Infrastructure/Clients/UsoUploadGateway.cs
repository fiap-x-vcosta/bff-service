using Application.Abstractions.Clients;
using Application.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Clients;

public sealed class UsoUploadGateway(
    HttpClient http,
    IConfiguration configuration,
    ILogger<UsoUploadGateway> logger) : IUsoUploadGateway
{
    public Task<IReadOnlyList<UsoDoMesDto>> ListarUsoMensalAsync(
        Guid userId,
        int meses,
        CancellationToken cancellationToken) =>
        SystemApiReader.GetAsync<IReadOnlyList<UsoDoMesDto>>(
            http,
            configuration,
            logger,
            $"system/upload/usuarios/{userId:D}/uso?meses={meses}",
            static root => root.GetProperty("meses")
                .EnumerateArray()
                .Select(m => new UsoDoMesDto(
                    m.GetRequiredString("mes"),
                    m.GetProperty("bytesEnviados").GetInt64()))
                .ToArray(),
            cancellationToken);
}
