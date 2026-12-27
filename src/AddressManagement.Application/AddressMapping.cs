using AddressManagement.Application.Contracts;
using AddressManagement.Domain;

namespace AddressManagement.Application;

internal static class AddressMapping
{
    public static AddressResponse ToResponse(this Address address) => new(
        address.Id,
        address.FirstName,
        address.LastName,
        address.Street,
        address.HouseNumber,
        address.PostalCode,
        address.City,
        address.Country,
        address.Email,
        address.RowVersion);

    public static AddressData ToData(this AddressWriteRequest request) => new(
        request.FirstName,
        request.LastName,
        request.Street,
        request.HouseNumber,
        request.PostalCode,
        request.City,
        request.Country,
        request.Email);

    /// <summary>Takes the sent values from the patch and all others from the current address.</summary>
    public static AddressData MergeInto(this PatchAddressRequest patch, Address current) => new(
        patch.IsSent(nameof(patch.FirstName)) ? patch.FirstName! : current.FirstName,
        patch.IsSent(nameof(patch.LastName)) ? patch.LastName! : current.LastName,
        patch.IsSent(nameof(patch.Street)) ? patch.Street! : current.Street,
        patch.IsSent(nameof(patch.HouseNumber)) ? patch.HouseNumber! : current.HouseNumber,
        patch.IsSent(nameof(patch.PostalCode)) ? patch.PostalCode! : current.PostalCode,
        patch.IsSent(nameof(patch.City)) ? patch.City! : current.City,
        patch.IsSent(nameof(patch.Country)) ? patch.Country! : current.Country,
        patch.IsSent(nameof(patch.Email)) ? patch.Email : current.Email);
}
