using System.ComponentModel.DataAnnotations;
using AddressManagement.Domain;

namespace AddressManagement.Application.Contracts;

/// <summary>
/// Partial update following JSON Merge Patch (RFC 7396): a missing property stays unchanged,
/// an explicit null removes the value. The setters record which properties were sent.
/// </summary>
public sealed class PatchAddressRequest : IValidatableObject
{
    private readonly HashSet<string> _sent = [];

    [StringLength(AddressLimits.Name)]
    public string? FirstName { get; set { field = value; _sent.Add(nameof(FirstName)); } }

    [StringLength(AddressLimits.Name)]
    public string? LastName { get; set { field = value; _sent.Add(nameof(LastName)); } }

    [StringLength(AddressLimits.Street)]
    public string? Street { get; set { field = value; _sent.Add(nameof(Street)); } }

    [StringLength(AddressLimits.HouseNumber)]
    public string? HouseNumber { get; set { field = value; _sent.Add(nameof(HouseNumber)); } }

    [StringLength(AddressLimits.PostalCode)]
    public string? PostalCode { get; set { field = value; _sent.Add(nameof(PostalCode)); } }

    [StringLength(AddressLimits.City)]
    public string? City { get; set { field = value; _sent.Add(nameof(City)); } }

    [StringLength(AddressLimits.Country)]
    public string? Country { get; set { field = value; _sent.Add(nameof(Country)); } }

    [EmailAddress, StringLength(AddressLimits.Email)]
    public string? Email { get; set { field = value; _sent.Add(nameof(Email)); } }

    public bool IsSent(string propertyName) => _sent.Contains(propertyName);

    // Email is the only optional field, so every other field that was sent needs a value.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        (string Name, string? Value)[] requiredFields =
        [
            (nameof(FirstName), FirstName),
            (nameof(LastName), LastName),
            (nameof(Street), Street),
            (nameof(HouseNumber), HouseNumber),
            (nameof(PostalCode), PostalCode),
            (nameof(City), City),
            (nameof(Country), Country)
        ];

        return requiredFields
            .Where(f => IsSent(f.Name) && string.IsNullOrWhiteSpace(f.Value))
            .Select(f => new ValidationResult($"The {f.Name} field must not be empty.", [f.Name]));
    }
}
