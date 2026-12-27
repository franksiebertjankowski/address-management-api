using System.ComponentModel.DataAnnotations;
using AddressManagement.Domain;

namespace AddressManagement.Application.Contracts;

/// <summary>Fields shared by create (POST) and full update (PUT).</summary>
public abstract class AddressWriteRequest
{
    [Required, StringLength(AddressLimits.Name)]
    public string FirstName { get; init; } = string.Empty;

    [Required, StringLength(AddressLimits.Name)]
    public string LastName { get; init; } = string.Empty;

    [Required, StringLength(AddressLimits.Street)]
    public string Street { get; init; } = string.Empty;

    [Required, StringLength(AddressLimits.HouseNumber)]
    public string HouseNumber { get; init; } = string.Empty;

    [Required, StringLength(AddressLimits.PostalCode)]
    public string PostalCode { get; init; } = string.Empty;

    [Required, StringLength(AddressLimits.City)]
    public string City { get; init; } = string.Empty;

    [Required, StringLength(AddressLimits.Country)]
    public string Country { get; init; } = string.Empty;

    [EmailAddress, StringLength(AddressLimits.Email)]
    public string? Email { get; init; }
}

public sealed class CreateAddressRequest : AddressWriteRequest;

public sealed class UpdateAddressRequest : AddressWriteRequest;
