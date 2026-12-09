using Application.Abstractions.Clients;

namespace Infrastructure.Clients;

public sealed class UploadGateway(HttpClient http) : IUploadGateway
{
    public HttpClient Http { get; } = http;
}
