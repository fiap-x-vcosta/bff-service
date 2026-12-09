using System.Net.Http.Headers;
using System.Text;
using Application.Abstractions.Clients;
using Application.Models;

namespace Infrastructure.Clients;

public sealed class AutenticacaoGateway(HttpClient http) : IAutenticacaoGateway
{
    public Task<ProxyResult> RegistrarAsync(string jsonBody, CancellationToken cancellationToken) =>
        PostJsonAsync("autenticacao/registro", jsonBody, cancellationToken);

    public Task<ProxyResult> LoginAsync(string jsonBody, CancellationToken cancellationToken) =>
        PostJsonAsync("autenticacao/login", jsonBody, cancellationToken);

    public async Task<ProxyResult> GetJwksAsync(CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "autenticacao/.well-known/jwks.json");
        return await HttpProxy.SendAsync(http, request, cancellationToken);
    }

    private async Task<ProxyResult> PostJsonAsync(string path, string jsonBody, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path);
        request.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        return await HttpProxy.SendAsync(http, request, cancellationToken);
    }
}
