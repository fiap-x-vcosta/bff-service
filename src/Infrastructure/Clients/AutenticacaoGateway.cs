using Application.Abstractions.Clients;

namespace Infrastructure.Clients;

public sealed class AutenticacaoGateway(HttpClient http) : IAutenticacaoGateway
{
    public HttpClient Http { get; } = http;
}
