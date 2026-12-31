namespace Application.Models;

public sealed record MeuPlanoDto(
    string Plano,
    int MaxVideoMb,
    int MaxUploadMbMes,
    IReadOnlyList<MeuPlanoMesDto> Meses);

public sealed record MeuPlanoMesDto(string Mes, string Plano, int MaxUploadMbMes, long BytesEnviados);

public sealed record LimitesPlanoDto(string Plano, int MaxVideoMb, int MaxUploadMbMes);

public sealed record PlanoDoMesDto(string Mes, string Plano, int MaxUploadMbMes);

public sealed record UsoDoMesDto(string Mes, long BytesEnviados);
