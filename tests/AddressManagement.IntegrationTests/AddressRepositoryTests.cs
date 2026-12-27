using AddressManagement.Application;
using AddressManagement.Application.Exceptions;
using AddressManagement.Domain;
using AddressManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AddressManagement.IntegrationTests;

public sealed class AddressRepositoryTests(AddressApiFactory factory) : IClassFixture<AddressApiFactory>
{
    private static readonly AddressData Data = new(
        "Anna", "Schmidt", "Hauptstraße", "12a", "57290", "Neunkirchen", "Deutschland", Email: null);

    [Fact]
    public async Task Parallel_changes_of_the_same_address_are_detected()
    {
        var id = await StoreAsync();

        // Two scopes behave like two requests that loaded the same version.
        await using var firstScope = factory.Services.CreateAsyncScope();
        await using var secondScope = factory.Services.CreateAsyncScope();
        var first = firstScope.ServiceProvider.GetRequiredService<IAddressRepository>();
        var second = secondScope.ServiceProvider.GetRequiredService<IAddressRepository>();
        var firstCopy = await first.GetByIdAsync(id, CancellationToken.None);
        var secondCopy = await second.GetByIdAsync(id, CancellationToken.None);

        firstCopy!.Update(Data with { City = "Siegen" });
        await first.SaveChangesAsync(CancellationToken.None);
        secondCopy!.Update(Data with { City = "Berlin" });

        await Assert.ThrowsAsync<ConcurrentUpdateException>(() => second.SaveChangesAsync(CancellationToken.None));
    }

    [Fact]
    public async Task Soft_deleted_address_stays_in_the_database()
    {
        var id = await StoreAsync();

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<IAddressService>()
                .DeleteAsync(id, null, CancellationToken.None);
        }

        await using var verifyScope = factory.Services.CreateAsyncScope();
        var dbContext = verifyScope.ServiceProvider.GetRequiredService<AddressDbContext>();
        Assert.False(await dbContext.Addresses.AnyAsync(a => a.Id == id));
        Assert.True(await dbContext.Addresses.IgnoreQueryFilters().AnyAsync(a => a.Id == id && a.DeletedAt != null));
    }

    private async Task<Guid> StoreAsync()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IAddressRepository>();
        var address = Address.Create(Data);
        repository.Add(address);
        await repository.SaveChangesAsync(CancellationToken.None);
        return address.Id;
    }
}
