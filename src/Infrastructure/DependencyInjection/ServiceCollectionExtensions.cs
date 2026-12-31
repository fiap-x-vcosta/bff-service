using Application.Abstractions.Caching;
using Application.Abstractions.Clients;
using Application.Abstractions.Progresso;
using Application.Options;
using BuildingBlocks.Http.Correlation;
using Application.Services;
using Infrastructure.Caching;
using Infrastructure.Clients;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<DownstreamOptions>(configuration.GetSection(DownstreamOptions.SectionName));
        services.Configure<ProgressCacheOptions>(configuration.GetSection(ProgressCacheOptions.SectionName));
        services.Configure<RedisOptions>(configuration.GetSection(RedisOptions.SectionName));

        var redis = configuration.GetSection(RedisOptions.SectionName).Get<RedisOptions>() ?? new RedisOptions();
        var useInMemory = redis.UseInMemory
            || string.IsNullOrWhiteSpace(redis.ConnectionString)
            || string.Equals(
                configuration["ASPNETCORE_ENVIRONMENT"],
                "Testing",
                StringComparison.OrdinalIgnoreCase);

        if (useInMemory)
        {
            services.AddDistributedMemoryCache();
        }
        else
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redis.ConnectionString;
            });
        }

        services.AddSingleton<IProgressCache, DistributedProgressCache>();
        services.AddScoped<IProgressoReader, ProgressoReader>();

        AddGatewayHttpClient<IAutenticacaoGateway, AutenticacaoGateway>(
            services,
            configuration,
            static o => o.Autenticacao);
        AddGatewayHttpClient<IUploadGateway, UploadGateway>(
            services,
            configuration,
            static o => o.Upload);
        AddGatewayHttpClient<IProcessamentoGateway, ProcessamentoGateway>(
            services,
            configuration,
            static o => o.Processamento);
        AddGatewayHttpClient<IAssinaturaGateway, AssinaturaGateway>(
            services,
            configuration,
            static o => o.Assinatura);
        AddGatewayHttpClient<IUsoUploadGateway, UsoUploadGateway>(
            services,
            configuration,
            static o => new ServiceEndpointOptions { BaseUrl = o.Upload.BaseUrl });

        return services;
    }

    private static void AddGatewayHttpClient<TClient, TImplementation>(
        IServiceCollection services,
        IConfiguration configuration,
        Func<DownstreamOptions, ServiceEndpointOptions> select)
        where TClient : class
        where TImplementation : class, TClient
    {
        services.AddHttpClient<TClient, TImplementation>((_, client) =>
        {
            var downstream = configuration.GetSection(DownstreamOptions.SectionName).Get<DownstreamOptions>()
                ?? new DownstreamOptions();
            var endpoint = select(downstream);
            if (!string.IsNullOrWhiteSpace(endpoint.BaseUrl))
            {
                client.BaseAddress = new Uri(endpoint.BaseUrl);
            }

            var timeoutSeconds = endpoint.TimeoutSeconds <= 0 ? 5 : endpoint.TimeoutSeconds;
            client.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
        }).AddCorrelationIdPropagation();
    }
}
