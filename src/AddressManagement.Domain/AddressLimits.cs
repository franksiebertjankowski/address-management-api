namespace AddressManagement.Domain;

/// <summary>Maximum lengths, shared by request validation and the EF Core mapping.</summary>
public static class AddressLimits
{
    public const int Name = 100;
    public const int Street = 200;
    public const int HouseNumber = 20;
    public const int PostalCode = 20;
    public const int City = 100;
    public const int Country = 100;
    public const int Email = 254;
}
