using Api.Extensions;
using Application.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Routing;

namespace UnitTests.Api;

public sealed class ProxyActionResultTests
{
    [Fact]
    public async Task From_EmptyBody_SetsStatusOnly()
    {
        var http = new DefaultHttpContext();
        http.Response.Body = new MemoryStream();
        var context = new ActionContext(http, new RouteData(), new ActionDescriptor());

        await ProxyActionResult.From(new ProxyResult(204, null, [])).ExecuteResultAsync(context);

        Assert.Equal(204, http.Response.StatusCode);
        Assert.Equal(0, http.Response.Body.Length);
    }

    [Fact]
    public async Task From_WithBody_WritesContentTypeAndBytes()
    {
        var http = new DefaultHttpContext();
        http.Response.Body = new MemoryStream();
        var context = new ActionContext(http, new RouteData(), new ActionDescriptor());
        var body = "{}"u8.ToArray();

        await ProxyActionResult.From(new ProxyResult(201, "application/json", body)).ExecuteResultAsync(context);

        Assert.Equal(201, http.Response.StatusCode);
        Assert.Equal("application/json", http.Response.ContentType);
        http.Response.Body.Position = 0;
        using var reader = new StreamReader(http.Response.Body);
        Assert.Equal("{}", await reader.ReadToEndAsync());
    }
}
