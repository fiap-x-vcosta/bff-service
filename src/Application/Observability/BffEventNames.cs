namespace Application.Observability;

public static class BffEventNames
{
    public const string ProgressoCacheInvalido = "bff.progresso.cache_invalido";

    public const string ProgressoUpstreamFalhou = "bff.progresso.upstream_falhou";

    public const string MeuPlanoUpstreamFalhou = "bff.meu_plano.upstream_falhou";

    public const string HostFatal = "bff.host.fatal";
}
