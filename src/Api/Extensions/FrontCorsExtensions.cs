using Application.Options;

namespace Api.Extensions;

public static class FrontCorsExtensions
{
    public const string PolicyName = "Front";

    private static readonly string[] AllowedHeaders = ["Authorization", "Content-Type"];
    private static readonly string[] AllowedMethods = ["GET", "POST"];

    public static string[] NormalizeOrigins(IEnumerable<string>? origins) =>
        (origins ?? [])
            .Where(static o => !string.IsNullOrWhiteSpace(o))
            .Select(static o => o.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToArray();

    public static IServiceCollection AddFrontCors(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<CorsOptions>(configuration.GetSection(CorsOptions.SectionName));

        var origins = NormalizeOrigins(
            configuration.GetSection(CorsOptions.SectionName).Get<CorsOptions>()?.AllowedOrigins);

        services.AddCors(options =>
        {
            options.AddPolicy(PolicyName, policy =>
            {
                if (origins.Length == 0)
                {
                    policy.SetIsOriginAllowed(_ => false);
                    return;
                }

                policy.WithOrigins(origins)
                    .WithHeaders(AllowedHeaders)
                    .WithMethods(AllowedMethods);
            });
        });

        return services;
    }
}
