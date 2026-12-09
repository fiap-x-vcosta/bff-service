using System.Text.Json;
using Application.Abstractions.Clients;
using Application.Models;
using BuildingBlocks.Http.Auth;
using Domain.Exceptions;
using Microsoft.Extensions.Configuration;

namespace Infrastructure.Clients;

public sealed class ProcessamentoGateway(HttpClient http, IConfiguration configuration) : IProcessamentoGateway
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<ProgressoDto?> ObterProgressoAsync(
        Guid videoId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"system/processamento/videos/{videoId:D}/progresso?userId={userId:D}");
        ApplyServiceKey(request);

        using var response = await http.SendAsync(request, cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Progresso falhou ({(int)response.StatusCode}): {body}",
                null,
                response.StatusCode);
        }

        var parsed = JsonSerializer.Deserialize<ProgressoResponse>(body, JsonOptions);
        if (parsed is null)
        {
            return null;
        }

        return new ProgressoDto(
            parsed.VideoId,
            parsed.Status,
            parsed.UltimoFrameProcessado,
            parsed.TotalFrames,
            parsed.ProgressoPercentual);
    }

    public async Task<DownloadDto> ObterZipAsync(Guid videoId, Guid userId, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"system/processamento/videos/{videoId:D}/zip?userId={userId:D}");
        ApplyServiceKey(request);

        using var response = await http.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            throw new DomainNotFoundException($"Zip não encontrado para o vídeo {videoId:D}.");
        }

        if (!response.IsSuccessStatusCode)
        {
            throw new BusinessRuleException($"Download falhou ({(int)response.StatusCode}): {body}");
        }

        var parsed = JsonSerializer.Deserialize<ZipResponse>(body, JsonOptions)
            ?? throw new BusinessRuleException("Resposta de zip inválida.");

        return new DownloadDto(parsed.VideoId, parsed.SignedUrl);
    }

    private void ApplyServiceKey(HttpRequestMessage request)
    {
        var key = configuration["ServiceAuth:Key"];
        if (!string.IsNullOrWhiteSpace(key))
        {
            request.Headers.TryAddWithoutValidation(ServiceKeyAuthorizeAttribute.HeaderName, key);
        }
    }

    private sealed class ProgressoResponse
    {
        public Guid VideoId { get; set; }

        public string Status { get; set; } = string.Empty;

        public int UltimoFrameProcessado { get; set; }

        public int TotalFrames { get; set; }

        public double ProgressoPercentual { get; set; }
    }

    private sealed class ZipResponse
    {
        public Guid VideoId { get; set; }

        public string SignedUrl { get; set; } = string.Empty;
    }
}
