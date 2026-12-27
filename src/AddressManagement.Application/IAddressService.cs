using AddressManagement.Application.Contracts;

namespace AddressManagement.Application;

/// <remarks>
/// <c>expectedVersion</c> is optional. If it is set and does not match the stored version,
/// a <see cref="Exceptions.VersionMismatchException"/> is thrown.
/// </remarks>
public interface IAddressService
{
    Task<AddressResponse> CreateAsync(CreateAddressRequest request, CancellationToken cancellationToken);

    Task<AddressResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<PagedResponse<AddressResponse>> SearchAsync(AddressListQuery query, CancellationToken cancellationToken);

    Task<AddressResponse> UpdateAsync(
        Guid id, UpdateAddressRequest request, Guid? expectedVersion, CancellationToken cancellationToken);

    Task<AddressResponse> PatchAsync(
        Guid id, PatchAddressRequest request, Guid? expectedVersion, CancellationToken cancellationToken);

    Task DeleteAsync(Guid id, Guid? expectedVersion, CancellationToken cancellationToken);
}
