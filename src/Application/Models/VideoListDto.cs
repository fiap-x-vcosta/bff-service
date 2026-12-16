namespace Application.Models;

public sealed record VideoListDto(
    IReadOnlyList<VideoListItemDto> Items,
    string? NextCursor,
    string? PrevCursor,
    int TotalCount,
    int TotalPages,
    int Limit);

public sealed record VideoListItemDto(
    Guid VideoId,
    string? NomeOriginal,
    string Status,
    string? Motivo,
    DateTime CriadoEm,
    double? DurationSeconds,
    int? Width,
    int? Height,
    long? SizeBytes,
    IReadOnlyList<string> Thumbs,
    ProgressoDto? Progresso);

public sealed record ListarVideosFiltro(
    int Limit,
    string? Cursor,
    string? Sort,
    string? Nome,
    IReadOnlyList<string> Statuses);
