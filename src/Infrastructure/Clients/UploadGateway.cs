using System.Net.Http.Json;
using System.Text.Json;
using Application.Abstractions.Clients;
using Application.Models;
using Domain.Exceptions;

namespace Infrastructure.Clients;

public sealed class UploadGateway(HttpClient http) : IUploadGateway
{
    public async Task<ProxyResult> CriarSessaoAsync(
        string? nomeOriginal,
        string? contentType,
        long? tamanhoBytes,
        string bearerToken,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "upload/videos");
        request.Content = JsonContent.Create(new
        {
            nomeOriginal,
            contentType,
            tamanhoBytes
        });
        HttpProxy.SetBearer(request, bearerToken);
        return await HttpProxy.SendAsync(http, request, cancellationToken);
    }

    public async Task<VideoListDto> ListarAsync(
        ListarVideosFiltro filtro,
        string bearerToken,
        CancellationToken cancellationToken)
    {
        var query = new List<string> { $"limit={filtro.Limit}" };
        if (!string.IsNullOrWhiteSpace(filtro.Cursor))
        {
            query.Add($"cursor={Uri.EscapeDataString(filtro.Cursor)}");
        }

        if (!string.IsNullOrWhiteSpace(filtro.Sort))
        {
            query.Add($"sort={Uri.EscapeDataString(filtro.Sort)}");
        }

        if (!string.IsNullOrWhiteSpace(filtro.Nome))
        {
            query.Add($"nome={Uri.EscapeDataString(filtro.Nome)}");
        }

        foreach (var status in filtro.Statuses)
        {
            query.Add($"status={Uri.EscapeDataString(status)}");
        }

        var path = "upload/videos?" + string.Join('&', query);
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        HttpProxy.SetBearer(request, bearerToken);
        using var response = await http.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new BusinessRuleException($"Listagem no upload falhou ({(int)response.StatusCode}): {body}");
        }

        using var doc = JsonDocument.Parse(body);
        if (!doc.RootElement.TryGetProperty("items", out var itemsEl) || itemsEl.ValueKind != JsonValueKind.Array)
        {
            throw new BusinessRuleException("Resposta de listagem inválida.");
        }

        var items = new List<VideoListItemDto>();
        foreach (var el in itemsEl.EnumerateArray())
        {
            var thumbs = new List<string>();
            if (el.TryGetProperty("thumbs", out var thumbsEl) && thumbsEl.ValueKind == JsonValueKind.Array)
            {
                foreach (var t in thumbsEl.EnumerateArray())
                {
                    if (t.ValueKind == JsonValueKind.String)
                    {
                        thumbs.Add(t.GetString() ?? string.Empty);
                    }
                }
            }

            items.Add(new VideoListItemDto(
                el.GetProperty("videoId").GetGuid(),
                el.TryGetProperty("nomeOriginal", out var nomeOriginal) && nomeOriginal.ValueKind == JsonValueKind.String
                    ? nomeOriginal.GetString()
                    : null,
                el.GetProperty("status").GetString() ?? string.Empty,
                el.TryGetProperty("motivo", out var motivo) && motivo.ValueKind != JsonValueKind.Null
                    ? motivo.GetString()
                    : null,
                el.GetProperty("criadoEm").GetDateTime(),
                ReadNullableDouble(el, "durationSeconds"),
                ReadNullableInt(el, "width"),
                ReadNullableInt(el, "height"),
                ReadNullableLong(el, "sizeBytes"),
                thumbs,
                Progresso: null));
        }

        string? nextCursor = null;
        if (doc.RootElement.TryGetProperty("nextCursor", out var cursorEl)
            && cursorEl.ValueKind == JsonValueKind.String)
        {
            nextCursor = cursorEl.GetString();
        }

        string? prevCursor = null;
        if (doc.RootElement.TryGetProperty("prevCursor", out var prevEl)
            && prevEl.ValueKind == JsonValueKind.String)
        {
            prevCursor = prevEl.GetString();
        }

        var totalCount = doc.RootElement.TryGetProperty("totalCount", out var totalEl)
            && totalEl.TryGetInt32(out var total)
            ? total
            : items.Count;
        var limit = doc.RootElement.TryGetProperty("limit", out var limitEl)
            && limitEl.TryGetInt32(out var lim)
            ? lim
            : filtro.Limit;
        var totalPages = doc.RootElement.TryGetProperty("totalPages", out var pagesEl)
            && pagesEl.TryGetInt32(out var pages)
            ? pages
            : totalCount == 0
                ? 0
                : (int)Math.Ceiling(totalCount / (double)limit);

        return new VideoListDto(items, nextCursor, prevCursor, totalCount, totalPages, limit);
    }

    public async Task<ProxyResult> GetThumbAsync(
        Guid videoId,
        int index,
        string bearerToken,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"upload/videos/{videoId:D}/thumbs/{index}");
        HttpProxy.SetBearer(request, bearerToken);
        return await HttpProxy.SendAsync(http, request, cancellationToken);
    }

    public async Task<ProxyResult> CancelarAsync(
        Guid videoId,
        string bearerToken,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"upload/videos/{videoId:D}/cancelamento");
        HttpProxy.SetBearer(request, bearerToken);
        return await HttpProxy.SendAsync(http, request, cancellationToken);
    }

    public async Task<ProxyResult> RetomarUploadAsync(
        Guid videoId,
        string? contentType,
        long? tamanhoBytes,
        string bearerToken,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"upload/videos/{videoId:D}/retomada-upload");
        request.Content = JsonContent.Create(new { contentType, tamanhoBytes });
        HttpProxy.SetBearer(request, bearerToken);
        return await HttpProxy.SendAsync(http, request, cancellationToken);
    }

    private static double? ReadNullableDouble(JsonElement el, string name)
    {
        if (!el.TryGetProperty(name, out var prop) || prop.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            return null;
        }

        return prop.GetDouble();
    }

    private static int? ReadNullableInt(JsonElement el, string name)
    {
        if (!el.TryGetProperty(name, out var prop) || prop.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            return null;
        }

        return prop.GetInt32();
    }

    private static long? ReadNullableLong(JsonElement el, string name)
    {
        if (!el.TryGetProperty(name, out var prop) || prop.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            return null;
        }

        return prop.GetInt64();
    }
}
