using System.Net.Http.Headers;
using Application.Models;

namespace Infrastructure.Clients;

internal static class HttpProxy
{
    public static async Task<ProxyResult> SendAsync(
        HttpClient http,
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        using var response = await http.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);
        var body = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        var contentType = response.Content.Headers.ContentType?.ToString();
        return new ProxyResult((int)response.StatusCode, contentType, body);
    }

    public static void SetBearer(HttpRequestMessage request, string bearerToken)
    {
        if (string.IsNullOrWhiteSpace(bearerToken))
        {
            return;
        }

        var token = bearerToken.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? bearerToken["Bearer ".Length..]
            : bearerToken;
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }
}
