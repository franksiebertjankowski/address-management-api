using AddressManagement.Application.Contracts;
using AddressManagement.Application.Exceptions;
using AddressManagement.Domain;
using Microsoft.Extensions.Logging;

namespace AddressManagement.Application;

public sealed partial class AddressService(
    IAddressRepository repository,
    TimeProvider timeProvider,
    ILogger<AddressService> logger) : IAddressService
{
    public async Task<AddressResponse> CreateAsync(
        CreateAddressRequest request, CancellationToken cancellationToken)
    {
        var address = Address.Create(request.ToData());

        repository.Add(address);
        await repository.SaveChangesAsync(cancellationToken);

        LogCreated(address.Id);
        return address.ToResponse();
    }

    public async Task<AddressResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var address = await LoadAsync(id, cancellationToken);
        return address.ToResponse();
    }

    public async Task<PagedResponse<AddressResponse>> SearchAsync(
        AddressListQuery query, CancellationToken cancellationToken)
    {
        var (items, totalCount) = await repository.SearchAsync(query, cancellationToken);

        return new PagedResponse<AddressResponse>(
            [.. items.Select(a => a.ToResponse())],
            query.Page,
            query.PageSize,
            totalCount);
    }

    public async Task<AddressResponse> UpdateAsync(
        Guid id, UpdateAddressRequest request, Guid? expectedVersion, CancellationToken cancellationToken)
    {
        var address = await LoadForChangeAsync(id, expectedVersion, cancellationToken);

        address.Update(request.ToData());
        await repository.SaveChangesAsync(cancellationToken);

        LogUpdated(id);
        return address.ToResponse();
    }

    public async Task<AddressResponse> PatchAsync(
        Guid id, PatchAddressRequest request, Guid? expectedVersion, CancellationToken cancellationToken)
    {
        var address = await LoadForChangeAsync(id, expectedVersion, cancellationToken);

        address.Update(request.MergeInto(address));
        await repository.SaveChangesAsync(cancellationToken);

        LogUpdated(id);
        return address.ToResponse();
    }

    public async Task DeleteAsync(Guid id, Guid? expectedVersion, CancellationToken cancellationToken)
    {
        var address = await LoadForChangeAsync(id, expectedVersion, cancellationToken);

        address.MarkAsDeleted(timeProvider.GetUtcNow());
        await repository.SaveChangesAsync(cancellationToken);

        LogDeleted(id);
    }

    private async Task<Address> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        await repository.GetByIdAsync(id, cancellationToken) ?? throw new AddressNotFoundException(id);

    private async Task<Address> LoadForChangeAsync(
        Guid id, Guid? expectedVersion, CancellationToken cancellationToken)
    {
        var address = await LoadAsync(id, cancellationToken);

        if (expectedVersion is not null && expectedVersion != address.RowVersion)
        {
            throw new VersionMismatchException(id);
        }

        return address;
    }

    // Only ids are logged. Names, streets and e-mail addresses are personal data (GDPR).
    [LoggerMessage(LogLevel.Information, "Address {AddressId} created")]
    private partial void LogCreated(Guid addressId);

    [LoggerMessage(LogLevel.Information, "Address {AddressId} updated")]
    private partial void LogUpdated(Guid addressId);

    [LoggerMessage(LogLevel.Information, "Address {AddressId} deleted")]
    private partial void LogDeleted(Guid addressId);
}
