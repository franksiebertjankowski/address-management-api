using AddressManagement.Domain;

namespace AddressManagement.UnitTests;

public sealed class AddressTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_rejects_an_empty_required_field(string city)
    {
        var data = new AddressData(
            "Anna", "Schmidt", "Hauptstraße", "12a", "57290", city, "Deutschland", Email: null);

        Assert.Throws<ArgumentException>(() => Address.Create(data));
    }
}
