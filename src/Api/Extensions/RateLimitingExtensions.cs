using System.Text.Json;
using System.Threading.RateLimiting;

namespace Api.Extensions;

public static class RateLimitingExtensions
{
    public const int PermitLimitPerWindow = 300;
    public static readonly TimeSpan Window = TimeSpan.FromSeconds(60);

    public static IServiceCollection AddFrontRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = static async (context, cancellationToken) =>
            {
                context.HttpContext.Response.ContentType = "application/problem+json";
                await JsonSerializer.SerializeAsync(
                    context.HttpContext.Response.Body,
                    new
                    {
                        type = "https://tools.ietf.org/html/rfc6585#section-4",
                        title = "Too Many Requests",
                        status = StatusCodes.Status429TooManyRequests,
                        detail = "Limite de requisições excedido. Tente novamente em instantes."
                    },
                    cancellationToken: cancellationToken);
            };

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
            {
                var path = httpContext.Request.Path;
                if (path.Equals("/health", StringComparison.OrdinalIgnoreCase))
                {
                    return RateLimitPartition.GetNoLimiter("health");
                }

                var key = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                return RateLimitPartition.GetFixedWindowLimiter(
                    key,
                    static _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = PermitLimitPerWindow,
                        Window = Window,
                        QueueLimit = 0,
                        AutoReplenishment = true
                    });
            });
        });

        return services;
    }
}
