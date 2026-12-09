using Application.Models;

namespace Application.Abstractions.Clients;

public interface IAutenticacaoGateway
{
    Task<ProxyResult> RegistrarAsync(string jsonBody, CancellationToken cancellationToken);

    Task<ProxyResult> LoginAsync(string jsonBody, CancellationToken cancellationToken);

    Task<ProxyResult> GetJwksAsync(CancellationToken cancellationToken);
}
