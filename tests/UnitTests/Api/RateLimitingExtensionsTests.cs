using System.Net;
using System.Text.Json;
using System.Threading.RateLimiting;
using Api.Extensions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace UnitTests.Api;

public sealed class RateLimitingExtensionsTests
{
    [Fact]
    public void PermitLimit_IsAtLeastThreeHundredPerMinute()
    {
        Assert.True(RateLimitingExtensions.PermitLimitPerWindow >= 300);
        Assert.Equal(60, RateLimitingExtensions.Window.TotalSeconds);
    }

    [Fact]
    public void AddFrontRateLimiting_SetsRejectionStatusCode()
    {
        using var provider = BuildProvider();
        var options = provider.GetRequiredService<IOptions<RateLimiterOptions>>().Value;

        Assert.Equal(StatusCodes.Status429TooManyRequests, options.RejectionStatusCode);
        Assert.NotNull(options.GlobalLimiter);
        Assert.NotNull(options.OnRejected);
    }

    [Fact]
    public async Task GlobalLimiter_HealthPath_IsNotLimited()
    {
        using var provider = BuildProvider();
        var options = provider.GetRequiredService<IOptions<RateLimiterOptions>>().Value;
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Path = "/health";

        using var lease = await options.GlobalLimiter!.AcquireAsync(httpContext);

        Assert.True(lease.IsAcquired);
    }

    [Fact]
    public async Task GlobalLimiter_WithRemoteIp_AcquiresLease()
    {
        using var provider = BuildProvider();
        var options = provider.GetRequiredService<IOptions<RateLimiterOptions>>().Value;
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Path = "/videos";
        httpContext.Connection.RemoteIpAddress = IPAddress.Parse("203.0.113.10");

        using var lease = await options.GlobalLimiter!.AcquireAsync(httpContext);

        Assert.True(lease.IsAcquired);
    }

    [Fact]
    public async Task GlobalLimiter_WithoutRemoteIp_UsesUnknownPartition()
    {
        using var provider = BuildProvider();
        var options = provider.GetRequiredService<IOptions<RateLimiterOptions>>().Value;
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Path = "/videos";

        using var lease = await options.GlobalLimiter!.AcquireAsync(httpContext);

        Assert.True(lease.IsAcquired);
    }

    [Fact]
    public async Task OnRejected_WritesProblemDetailsJson()
    {
        using var provider = BuildProvider();
        var options = provider.GetRequiredService<IOptions<RateLimiterOptions>>().Value;
        var httpContext = new DefaultHttpContext();
        httpContext.Response.Body = new MemoryStream();

        using var limiter = new FixedWindowRateLimiter(new FixedWindowRateLimiterOptions
        {
            PermitLimit = 1,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = false
        });
        using var first = await limiter.AcquireAsync();
        Assert.True(first.IsAcquired);
        using var lease = await limiter.AcquireAsync();
        Assert.False(lease.IsAcquired);

        await options.OnRejected!(
            new OnRejectedContext { HttpContext = httpContext, Lease = lease },
            CancellationToken.None);

        Assert.Equal("application/problem+json", httpContext.Response.ContentType);
        httpContext.Response.Body.Position = 0;
        using var document = await JsonDocument.ParseAsync(httpContext.Response.Body);
        Assert.Equal("Too Many Requests", document.RootElement.GetProperty("title").GetString());
        Assert.Equal(StatusCodes.Status429TooManyRequests, document.RootElement.GetProperty("status").GetInt32());
        Assert.Contains("Limite de requisições", document.RootElement.GetProperty("detail").GetString());
    }

    private static ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();
        services.AddFrontRateLimiting();
        return services.BuildServiceProvider();
    }
}
