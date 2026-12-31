using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace IntegrationTests.Infrastructure;

public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    public CustomWebApplicationFactory()
    {
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Testing");
        Environment.SetEnvironmentVariable("Jwt__DefaultScheme", "Usuario");
        Environment.SetEnvironmentVariable("Jwt__Schemes__Usuario__Issuer", "autenticacao-service");
        Environment.SetEnvironmentVariable("Jwt__Schemes__Usuario__Audience", "fiap-x");
        Environment.SetEnvironmentVariable("Jwt__Schemes__Usuario__RequireHttpsMetadata", "false");
        Environment.SetEnvironmentVariable("Jwt__Schemes__Usuario__PublicKeyPem", TestJwt.PublicKeyPem);
        Environment.SetEnvironmentVariable("ServiceAuth__Key", "integration-service-auth-key");
        Environment.SetEnvironmentVariable("Redis__UseInMemory", "true");
        Environment.SetEnvironmentVariable("Downstream__Autenticacao__BaseUrl", "http://localhost:8081");
        Environment.SetEnvironmentVariable("Downstream__Upload__BaseUrl", "http://localhost:8082");
        Environment.SetEnvironmentVariable("Downstream__Processamento__BaseUrl", "http://localhost:8083");
        Environment.SetEnvironmentVariable("Downstream__Assinatura__BaseUrl", "http://localhost:8088");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
    }
}

[CollectionDefinition(nameof(IntegrationFixture))]
public sealed class IntegrationFixture : ICollectionFixture<CustomWebApplicationFactory>;
