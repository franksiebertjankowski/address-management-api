namespace AddressManagement.Domain;

public class Address
{
    // Required by EF Core.
    private Address()
    {
    }

    public Guid Id { get; private set; }
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public string Street { get; private set; } = string.Empty;
    public string HouseNumber { get; private set; } = string.Empty;
    public string PostalCode { get; private set; } = string.Empty;
    public string City { get; private set; } = string.Empty;
    public string Country { get; private set; } = string.Empty;
    public string? Email { get; private set; }

    /// <summary>Changes with every modification. EF Core uses it as concurrency token.</summary>
    public Guid RowVersion { get; private set; }

    public DateTimeOffset? DeletedAt { get; private set; }

    public static Address Create(AddressData data)
    {
        var address = new Address { Id = Guid.NewGuid() };
        address.Update(data);
        return address;
    }

    public void Update(AddressData data)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(data.FirstName);
        ArgumentException.ThrowIfNullOrWhiteSpace(data.LastName);
        ArgumentException.ThrowIfNullOrWhiteSpace(data.Street);
        ArgumentException.ThrowIfNullOrWhiteSpace(data.HouseNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(data.PostalCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(data.City);
        ArgumentException.ThrowIfNullOrWhiteSpace(data.Country);

        FirstName = data.FirstName;
        LastName = data.LastName;
        Street = data.Street;
        HouseNumber = data.HouseNumber;
        PostalCode = data.PostalCode;
        City = data.City;
        Country = data.Country;
        Email = data.Email;
        RowVersion = Guid.NewGuid();
    }

    public void MarkAsDeleted(DateTimeOffset deletedAt)
    {
        DeletedAt = deletedAt;
        RowVersion = Guid.NewGuid();
    }
}
