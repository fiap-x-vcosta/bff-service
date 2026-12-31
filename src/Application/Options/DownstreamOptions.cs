namespace Application.Options;

public sealed class DownstreamOptions
{
    public const string SectionName = "Downstream";

    public ServiceEndpointOptions Autenticacao { get; init; } = new();

    public ServiceEndpointOptions Upload { get; init; } = new();

    public ServiceEndpointOptions Processamento { get; init; } = new();

    public ServiceEndpointOptions Assinatura { get; init; } = new();
}

public sealed class ServiceEndpointOptions
{
    public string BaseUrl { get; init; } = string.Empty;

    public int TimeoutSeconds { get; init; } = 5;
}
