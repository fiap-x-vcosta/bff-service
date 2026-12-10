using System.Net.Http.Headers;
using System.Text.Json;
using Application.Abstractions.Clients;
using Application.Models;
using Domain.Exceptions;

namespace Infrastructure.Clients;

public sealed class UploadGateway(HttpClient http) : IUploadGateway
{
    public async Task<ProxyResult> UploadAsync(
        Stream fileStream,
        string fileName,
        string contentType,
        string bearerToken,
        CancellationToken cancellationToken)
    {
        using var content = new MultipartFormDataContent();
        var streamContent = new StreamContent(fileStream);
        if (!string.IsNullOrWhiteSpace(contentType))
        {
            streamContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        }

        content.Add(streamContent, "arquivo", string.IsNullOrWhiteSpace(fileName) ? "video.bin" : fileName);

        using var request = new HttpRequestMessage(HttpMethod.Post, "upload/videos");
        request.Content = content;
        HttpProxy.SetBearer(request, bearerToken);
        return await HttpProxy.SendAsync(http, request, cancellationToken);
    }

    public async Task<VideoListDto> ListarAsync(
        int limit,
        string? cursor,
        string bearerToken,
        CancellationToken cancellationToken)
    {
        var path = $"upload/videos?limit={limit}";
        if (!string.IsNullOrWhiteSpace(cursor))
        {
            path += $"&cursor={Uri.EscapeDataString(cursor)}";
        }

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

        return new VideoListDto(items, nextCursor);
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
