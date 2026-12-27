namespace AddressManagement.Domain;

/// <summary>The editable values of an address, without identity or technical fields.</summary>
public sealed record AddressData(
    string FirstName,
    string LastName,
    string Street,
    string HouseNumber,
    string PostalCode,
    string City,
    string Country,
    string? Email);
