using Application.Abstractions.Clients;

namespace Infrastructure.Clients;

public sealed class ProcessamentoGateway(HttpClient http) : IProcessamentoGateway
{
    public HttpClient Http { get; } = http;
}
