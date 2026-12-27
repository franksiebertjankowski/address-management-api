using AddressManagement.Application;
using AddressManagement.Application.Contracts;
using AddressManagement.Domain;
using AddressManagement.Infrastructure.Caching;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;

namespace AddressManagement.UnitTests;

public sealed class CachedAddressServiceTests
{
    private readonly FakeAddressRepository _repository = new();
    private readonly CachedAddressService _service;
    private readonly Address _address = Address.Create(new AddressData(
        "Anna", "Schmidt", "Hauptstraße", "12a", "57290", "Neunkirchen", "Deutschland", Email: null));

    public CachedAddressServiceTests()
    {
        _repository.Addresses.Add(_address);
        _service = new CachedAddressService(
            new AddressService(_repository, TimeProvider.System, NullLogger<AddressService>.Instance),
            new MemoryCache(new MemoryCacheOptions()));
    }

    [Fact]
    public async Task Second_read_is_served_from_the_cache()
    {
        await _service.GetByIdAsync(_address.Id, CancellationToken.None);
        _repository.Addresses.Clear();

        var response = await _service.GetByIdAsync(_address.Id, CancellationToken.None);

        Assert.Equal(_address.Id, response.Id);
    }

    [Fact]
    public async Task Change_removes_the_cached_address()
    {
        await _service.GetByIdAsync(_address.Id, CancellationToken.None);
        await _service.PatchAsync(
            _address.Id, new PatchAddressRequest { City = "Siegen" }, null, CancellationToken.None);

        var response = await _service.GetByIdAsync(_address.Id, CancellationToken.None);

        Assert.Equal("Siegen", response.City);
    }
}
