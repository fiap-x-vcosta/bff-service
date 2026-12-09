using Infrastructure.Clients;

namespace UnitTests.Clients;

public sealed class GatewayTests
{
    [Fact]
    public void AutenticacaoGateway_ExposesHttpClient()
    {
        using var http = new HttpClient();
        var sut = new AutenticacaoGateway(http);
        Assert.Same(http, sut.Http);
    }

    [Fact]
    public void UploadGateway_ExposesHttpClient()
    {
        using var http = new HttpClient();
        var sut = new UploadGateway(http);
        Assert.Same(http, sut.Http);
    }

    [Fact]
    public void ProcessamentoGateway_ExposesHttpClient()
    {
        using var http = new HttpClient();
        var sut = new ProcessamentoGateway(http);
        Assert.Same(http, sut.Http);
    }
}
