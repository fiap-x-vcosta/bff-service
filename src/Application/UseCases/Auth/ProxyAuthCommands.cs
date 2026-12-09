using Application.Abstractions.Clients;
using Application.Models;
using MediatR;

namespace Application.UseCases.Auth;

public sealed record ProxyRegistroCommand(string JsonBody) : IRequest<ProxyResult>;

public sealed record ProxyLoginCommand(string JsonBody) : IRequest<ProxyResult>;

public sealed record ProxyJwksQuery : IRequest<ProxyResult>;

public sealed class ProxyRegistroCommandHandler(IAutenticacaoGateway gateway)
    : IRequestHandler<ProxyRegistroCommand, ProxyResult>
{
    public Task<ProxyResult> Handle(ProxyRegistroCommand request, CancellationToken cancellationToken) =>
        gateway.RegistrarAsync(request.JsonBody, cancellationToken);
}

public sealed class ProxyLoginCommandHandler(IAutenticacaoGateway gateway)
    : IRequestHandler<ProxyLoginCommand, ProxyResult>
{
    public Task<ProxyResult> Handle(ProxyLoginCommand request, CancellationToken cancellationToken) =>
        gateway.LoginAsync(request.JsonBody, cancellationToken);
}

public sealed class ProxyJwksQueryHandler(IAutenticacaoGateway gateway)
    : IRequestHandler<ProxyJwksQuery, ProxyResult>
{
    public Task<ProxyResult> Handle(ProxyJwksQuery request, CancellationToken cancellationToken) =>
        gateway.GetJwksAsync(cancellationToken);
}
