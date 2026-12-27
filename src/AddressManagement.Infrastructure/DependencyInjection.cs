using AddressManagement.Application;
using AddressManagement.Infrastructure.Caching;
using AddressManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;

namespace AddressManagement.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddAddressManagement(this IServiceCollection services, string databaseName)
    {
        services.AddDbContext<AddressDbContext>(options => options.UseInMemoryDatabase(databaseName));
        services.AddScoped<IAddressRepository, AddressRepository>();

        services.AddMemoryCache();
        services.AddSingleton(TimeProvider.System);

        services.AddScoped<AddressService>();
        services.AddScoped<IAddressService>(provider => new CachedAddressService(
            provider.GetRequiredService<AddressService>(),
            provider.GetRequiredService<IMemoryCache>()));

        return services;
    }
}
