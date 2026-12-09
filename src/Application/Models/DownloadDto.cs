namespace Application.Models;

public sealed record DownloadDto(Guid VideoId, string SignedUrl);
