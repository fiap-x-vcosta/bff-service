using Application.Options;

namespace UnitTests.Options;

public sealed class DownstreamAndRedisOptionsTests
{
    [Fact]
    public void Downstream_Defaults_AreSensible()
    {
        var options = new DownstreamOptions();
        Assert.Equal(string.Empty, options.Autenticacao.BaseUrl);
        Assert.Equal(5, options.Autenticacao.TimeoutSeconds);
        Assert.Equal(5, options.Upload.TimeoutSeconds);
        Assert.Equal(5, options.Processamento.TimeoutSeconds);
        Assert.Equal(5, options.Assinatura.TimeoutSeconds);
    }

    [Fact]
    public void Redis_Defaults_EmptyConnection()
    {
        var options = new RedisOptions();
        Assert.Equal(string.Empty, options.ConnectionString);
        Assert.False(options.UseInMemory);
    }

    [Fact]
    public void ServiceEndpoint_CustomTimeout_IsKept()
    {
        var endpoint = new ServiceEndpointOptions { BaseUrl = "http://x", TimeoutSeconds = 30 };
        Assert.Equal("http://x", endpoint.BaseUrl);
        Assert.Equal(30, endpoint.TimeoutSeconds);
    }
}
