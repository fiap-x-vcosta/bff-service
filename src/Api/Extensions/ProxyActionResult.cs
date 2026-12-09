using Application.Models;
using Microsoft.AspNetCore.Mvc;

namespace Api.Extensions;

public static class ProxyActionResult
{
    public static IActionResult From(ProxyResult result) => new ProxyStatusResult(result);

    private sealed class ProxyStatusResult(ProxyResult result) : IActionResult
    {
        public async Task ExecuteResultAsync(ActionContext context)
        {
            var response = context.HttpContext.Response;
            response.StatusCode = result.StatusCode;
            if (!string.IsNullOrWhiteSpace(result.ContentType))
            {
                response.ContentType = result.ContentType;
            }

            if (result.Body.Length > 0)
            {
                await response.Body.WriteAsync(result.Body);
            }
        }
    }
}
