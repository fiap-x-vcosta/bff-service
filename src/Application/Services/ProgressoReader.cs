using System.Text.Json;
using Application.Abstractions.Caching;
using Application.Abstractions.Clients;
using Application.Abstractions.Progresso;
using Application.Models;
using Application.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Application.Services;

public sealed class ProgressoReader(
    IProgressCache cache,
    IProcessamentoGateway processamento,
    IOptions<ProgressCacheOptions> options,
    ILogger<ProgressoReader> logger) : IProgressoReader
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<ProgressoDto?> GetAsync(Guid userId, Guid videoId, CancellationToken cancellationToken)
    {
        var cached = await cache.GetAsync(userId, videoId, cancellationToken);
        if (!string.IsNullOrWhiteSpace(cached))
        {
            try
            {
                return JsonSerializer.Deserialize<ProgressoDto>(cached, JsonOptions);
            }
            catch (JsonException ex)
            {
                logger.LogWarning(ex, "Cache de progresso inválido para {VideoId}", videoId);
            }
        }

        try
        {
            var dto = await processamento.ObterProgressoAsync(videoId, userId, cancellationToken);
            if (dto is null)
            {
                return null;
            }

            var payload = JsonSerializer.Serialize(dto, JsonOptions);
            await cache.SetAsync(userId, videoId, payload, options.Value.Ttl, cancellationToken);
            return dto;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or OperationCanceledException)
        {
            if (cancellationToken.IsCancellationRequested && ex is OperationCanceledException)
            {
                throw;
            }

            logger.LogWarning(ex, "Falha ao obter progresso de {VideoId}; retornando null", videoId);
            return null;
        }
    }
}
