namespace Application.Models;

public sealed record ProgressoDto(
    Guid VideoId,
    string Status,
    int UltimoFrameProcessado,
    int TotalFrames,
    double ProgressoPercentual);
