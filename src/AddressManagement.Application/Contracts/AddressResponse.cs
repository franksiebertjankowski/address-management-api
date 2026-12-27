namespace AddressManagement.Application.Contracts;

public sealed record AddressResponse(
    Guid Id,
    string FirstName,
    string LastName,
    string Street,
    string HouseNumber,
    string PostalCode,
    string City,
    string Country,
    string? Email,
    Guid RowVersion);
