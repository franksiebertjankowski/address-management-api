using System.ComponentModel.DataAnnotations;

namespace AddressManagement.Application.Contracts;

public enum AddressSortField
{
    LastName,
    FirstName,
    City,
    PostalCode,
    Country
}

public enum SortDirection
{
    Asc,
    Desc
}

public sealed class AddressListQuery
{
    public string? City { get; init; }

    public string? PostalCode { get; init; }

    [Range(1, 100_000)]
    public int Page { get; init; } = 1;

    [Range(1, 100)]
    public int PageSize { get; init; } = 20;

    public AddressSortField SortBy { get; init; } = AddressSortField.LastName;

    public SortDirection SortDirection { get; init; } = SortDirection.Asc;
}
