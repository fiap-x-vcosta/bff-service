namespace Application.Models;

public sealed record VideoListDto(
    IReadOnlyList<VideoListItemDto> Items,
    string? NextCursor);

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
