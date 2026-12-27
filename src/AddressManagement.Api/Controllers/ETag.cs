namespace AddressManagement.Api.Controllers;

/// <summary>Converts between the row version and the HTTP headers ETag and If-Match.</summary>
internal static class ETag
{
    public static string Format(Guid rowVersion) => $"\"{rowVersion}\"";

    /// <returns>The expected version, or null if the client accepts any version.</returns>
    public static Guid? ParseIfMatch(string? ifMatch)
    {
        if (string.IsNullOrWhiteSpace(ifMatch) || ifMatch.Trim() == "*")
        {
            return null;
        }

        return Guid.TryParse(ifMatch.Trim().Trim('"'), out var rowVersion)
            ? rowVersion
            : throw new BadHttpRequestException("The If-Match header must contain the ETag of the address.");
    }
}
