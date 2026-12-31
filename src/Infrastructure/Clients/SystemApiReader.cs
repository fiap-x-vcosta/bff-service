using System.Net.Http.Json;
using System.Text.Json;
using Application.Observability;
using BuildingBlocks.Http.Auth;
using Domain.Exceptions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Clients;

internal static class SystemApiReader
{
    public const string MensagemIndisponivel =
        "Não foi possível consultar o seu plano. Tente novamente em instantes.";

    public static async Task<T> GetAsync<T>(
        HttpClient http,
        IConfiguration configuration,
        ILogger logger,
        string path,
        Func<JsonElement, T> map,
        CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, path);
            var key = configuration["ServiceAuth:Key"];
            if (!string.IsNullOrWhiteSpace(key))
            {
                request.Headers.TryAddWithoutValidation(ServiceKeyAuthorizeAttribute.HeaderName, key);
            }

            using var response = await http.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            return map(await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken));
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            using (logger.BeginScope(new Dictionary<string, object>
                   {
                       ["eventName"] = BffEventNames.MeuPlanoUpstreamFalhou
                   }))
            {
                logger.LogWarning(ex, "Consulta para o Meu Plano falhou em {Path}", path);
            }

            throw new DownstreamUnavailableException(MensagemIndisponivel);
        }
    }

    public static string GetRequiredString(this JsonElement element, string name) =>
        element.GetProperty(name).GetString()
        ?? throw new InvalidOperationException($"Campo '{name}' ausente na resposta.");
}
