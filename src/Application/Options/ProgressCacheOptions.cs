namespace Application.Options;

public sealed class ProgressCacheOptions
{
    public const string SectionName = "ProgressCache";

    public const int DefaultTtlSeconds = 3;

    public int TtlSeconds { get; init; } = DefaultTtlSeconds;

    public TimeSpan Ttl => TimeSpan.FromSeconds(TtlSeconds <= 0 ? DefaultTtlSeconds : TtlSeconds);
}
