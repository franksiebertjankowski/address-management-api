using AddressManagement.Application;
using AddressManagement.Application.Contracts;
using AddressManagement.Domain;

namespace AddressManagement.UnitTests;

/// <summary>In-memory stand-in, so that the service tests need neither EF Core nor a mocking library.</summary>
internal sealed class FakeAddressRepository : IAddressRepository
{
    public List<Address> Addresses { get; } = [];

    public int SaveCount { get; private set; }

    public Task<Address?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Addresses.SingleOrDefault(a => a.Id == id));

    public Task<(IReadOnlyList<Address> Items, int TotalCount)> SearchAsync(
        AddressListQuery query, CancellationToken cancellationToken)
    {
        IReadOnlyList<Address> items =
            [.. Addresses.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)];
        return Task.FromResult((items, Addresses.Count));
    }

    public void Add(Address address) => Addresses.Add(address);

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        SaveCount++;
        return Task.CompletedTask;
    }
}
