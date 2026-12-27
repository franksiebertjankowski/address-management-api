using AddressManagement.Application;
using AddressManagement.Application.Contracts;
using Microsoft.Extensions.Caching.Memory;

namespace AddressManagement.Infrastructure.Caching;

/// <summary>
/// Decorator that caches single addresses. Every change removes the entry (cache-aside);
/// the short lifetime limits how long a stale value can survive a race.
/// </summary>
public sealed class CachedAddressService(IAddressService inner, IMemoryCache cache) : IAddressService
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(60);

    public Task<AddressResponse> CreateAsync(CreateAddressRequest request, CancellationToken cancellationToken) =>
        inner.CreateAsync(request, cancellationToken);

    public async Task<AddressResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        if (cache.TryGetValue(Key(id), out AddressResponse? cached) && cached is not null)
        {
            return cached;
        }

        var address = await inner.GetByIdAsync(id, cancellationToken);
        cache.Set(Key(id), address, Lifetime);
        return address;
    }

    public Task<PagedResponse<AddressResponse>> SearchAsync(
        AddressListQuery query, CancellationToken cancellationToken) =>
        inner.SearchAsync(query, cancellationToken);

    public async Task<AddressResponse> UpdateAsync(
        Guid id, UpdateAddressRequest request, Guid? expectedVersion, CancellationToken cancellationToken)
    {
        var address = await inner.UpdateAsync(id, request, expectedVersion, cancellationToken);
        cache.Remove(Key(id));
        return address;
    }

    public async Task<AddressResponse> PatchAsync(
        Guid id, PatchAddressRequest request, Guid? expectedVersion, CancellationToken cancellationToken)
    {
        var address = await inner.PatchAsync(id, request, expectedVersion, cancellationToken);
        cache.Remove(Key(id));
        return address;
    }

    public async Task DeleteAsync(Guid id, Guid? expectedVersion, CancellationToken cancellationToken)
    {
        await inner.DeleteAsync(id, expectedVersion, cancellationToken);
        cache.Remove(Key(id));
    }

    private static string Key(Guid id) => $"address:{id}";
}
