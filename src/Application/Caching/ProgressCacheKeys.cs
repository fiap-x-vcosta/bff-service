namespace Application.Caching;

public static class ProgressCacheKeys
{
    public static string ForVideo(Guid userId, Guid videoId) =>
        $"bff:progresso:{userId:D}:{videoId:D}";
}
