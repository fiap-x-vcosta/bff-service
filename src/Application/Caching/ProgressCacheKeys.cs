namespace Application.Caching;

public static class ProgressCacheKeys
{
    public static string ForVideo(Guid videoId) => $"bff:progresso:{videoId:D}";
}
