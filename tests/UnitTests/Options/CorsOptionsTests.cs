using Application.Options;

namespace UnitTests.Options;

public sealed class CorsOptionsTests
{
    [Fact]
    public void Defaults_EmptyOrigins()
    {
        var options = new CorsOptions();
        Assert.Empty(options.AllowedOrigins);
        Assert.Equal("Cors", CorsOptions.SectionName);
    }

    [Fact]
    public void AllowedOrigins_CanBeSet()
    {
        var options = new CorsOptions
        {
            AllowedOrigins = ["https://www.vcosta-fiap.online", "http://localhost:5173"]
        };

        Assert.Equal(2, options.AllowedOrigins.Length);
        Assert.Contains("https://www.vcosta-fiap.online", options.AllowedOrigins);
    }
}
