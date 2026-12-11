using BuildingBlocks.Http.Middleware;

namespace Api.Extensions;

public static class WebApplicationExtensions
{
    public const string PathBase = "/bff";

    public static void UseApiConfiguration(this WebApplication app)
    {
        app.UsePathBase(PathBase);
        app.UseCors(FrontCorsExtensions.PolicyName);
        app.UseRateLimiter();
        app.UseMiddleware<RequestIdMiddleware>();
        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint($"{PathBase}/swagger/v1/swagger.json", "bff-service v1");
            options.RoutePrefix = "swagger";
        });
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
    }
}
