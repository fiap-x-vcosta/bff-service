using Api.Extensions;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace UnitTests.Api;

public sealed class FrontCorsExtensionsTests
{
    [Fact]
    public void NormalizeOrigins_TrimsDedupsAndDropsBlanks()
    {
        var normalized = FrontCorsExtensions.NormalizeOrigins(
        [
            " http://localhost:5173 ",
            "",
            "http://localhost:5173",
            "https://www.vcosta-fiap.online"
        ]);

        Assert.Equal(
            ["http://localhost:5173", "https://www.vcosta-fiap.online"],
            normalized);
    }

    [Fact]
    public void NormalizeOrigins_Null_ReturnsEmpty()
    {
        Assert.Empty(FrontCorsExtensions.NormalizeOrigins(null));
    }

    [Fact]
    public async Task AddFrontCors_WithOrigins_BuildsAllowListPolicy()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Cors:AllowedOrigins:0"] = "http://localhost:5173",
                ["Cors:AllowedOrigins:1"] = "https://www.vcosta-fiap.online"
            })
            .Build();

        services.AddFrontCors(configuration);
        using var provider = services.BuildServiceProvider();
        var cors = provider.GetRequiredService<ICorsPolicyProvider>();
        var policy = await cors.GetPolicyAsync(new DefaultHttpContext(), FrontCorsExtensions.PolicyName);

        Assert.NotNull(policy);
        Assert.Contains("http://localhost:5173", policy.Origins);
        Assert.Contains("https://www.vcosta-fiap.online", policy.Origins);
        Assert.Contains("Authorization", policy.Headers);
        Assert.Contains("Content-Type", policy.Headers);
        Assert.Contains("GET", policy.Methods);
        Assert.Contains("POST", policy.Methods);
    }

    [Fact]
    public async Task AddFrontCors_WithoutOrigins_BuildsDenyAllPolicy()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection().Build();

        services.AddFrontCors(configuration);
        using var provider = services.BuildServiceProvider();
        var cors = provider.GetRequiredService<ICorsPolicyProvider>();
        var policy = await cors.GetPolicyAsync(new DefaultHttpContext(), FrontCorsExtensions.PolicyName);

        Assert.NotNull(policy);
        Assert.Empty(policy.Origins);
        Assert.False(policy.IsOriginAllowed("http://localhost:5173"));
    }
}
