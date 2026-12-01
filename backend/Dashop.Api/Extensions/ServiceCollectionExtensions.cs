using Dashop.Api.Infrastructure.Options;

namespace Dashop.Api.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>Registers the app's own services. Later stages add to this method.</summary>
    public static IServiceCollection AddDashop(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<DataOptions>(configuration.GetSection(DataOptions.SectionName));
        services.AddSingleton(TimeProvider.System);

        return services;
    }
}
