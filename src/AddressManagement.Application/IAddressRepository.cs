using AddressManagement.Application.Contracts;
using AddressManagement.Domain;

namespace AddressManagement.Application;

public interface IAddressRepository
{
    Task<Address?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<(IReadOnlyList<Address> Items, int TotalCount)> SearchAsync(
        AddressListQuery query,
        CancellationToken cancellationToken);

    void Add(Address address);

    /// <exception cref="Exceptions.ConcurrentUpdateException">The address was changed since it was loaded.</exception>
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
