using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using AddressManagement.Application.Contracts;

namespace AddressManagement.IntegrationTests;

public sealed class AddressesEndpointTests(AddressApiFactory factory) : IClassFixture<AddressApiFactory>
{
    private const string Url = "/api/addresses";

    private readonly HttpClient _client = factory.CreateAdminClient();

    [Fact]
    public async Task Post_returns_201_with_location_of_the_new_address()
    {
        var response = await _client.PostAsJsonAsync(Url, NewAddress());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.ETag);

        var created = await ReadAsync<AddressResponse>(response);
        Assert.EndsWith($"{Url}/{created.Id}", response.Headers.Location!.ToString(), StringComparison.OrdinalIgnoreCase);

        var loaded = await _client.GetFromJsonAsync<AddressResponse>(response.Headers.Location);
        Assert.Equal(created, loaded);
    }

    [Theory]
    [InlineData("FirstName")]
    [InlineData("LastName")]
    [InlineData("Street")]
    [InlineData("HouseNumber")]
    [InlineData("PostalCode")]
    [InlineData("City")]
    [InlineData("Country")]
    public async Task Post_without_required_field_returns_400_problem_details(string missingField)
    {
        var body = NewAddress();
        body.Remove(missingField);

        var response = await _client.PostAsJsonAsync(Url, body);

        var problem = await AssertProblemAsync(response, HttpStatusCode.BadRequest);
        Assert.True(problem.GetProperty("errors").TryGetProperty(missingField, out _));
    }

    [Fact]
    public async Task Post_with_invalid_email_returns_400()
    {
        var body = NewAddress();
        body["Email"] = "not-an-email";

        await AssertProblemAsync(await _client.PostAsJsonAsync(Url, body), HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Post_without_email_is_allowed()
    {
        var body = NewAddress();
        body.Remove("Email");

        var response = await _client.PostAsJsonAsync(Url, body);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Unknown_id_returns_404_problem_details_for_every_method()
    {
        var url = $"{Url}/{Guid.NewGuid()}";

        await AssertProblemAsync(await _client.GetAsync(url), HttpStatusCode.NotFound);
        await AssertProblemAsync(await _client.PutAsJsonAsync(url, NewAddress()), HttpStatusCode.NotFound);
        await AssertProblemAsync(await _client.PatchAsJsonAsync(url, new { city = "Siegen" }), HttpStatusCode.NotFound);
        await AssertProblemAsync(await _client.DeleteAsync(url), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task List_filters_by_city_and_postal_code()
    {
        var city = UniqueCity();
        await CreateAsync(city, postalCode: "11111");
        await CreateAsync(city, postalCode: "22222");

        var byCity = await ListAsync($"city={city.ToUpperInvariant()}");
        var byBoth = await ListAsync($"city={city}&postalCode=22222");

        Assert.Equal(2, byCity.TotalCount);
        Assert.Equal("22222", Assert.Single(byBoth.Items).PostalCode);
    }

    [Fact]
    public async Task List_sorts_and_pages()
    {
        var city = UniqueCity();
        foreach (var lastName in new[] { "Berg", "Arndt", "Claus" })
        {
            await CreateAsync(city, lastName: lastName);
        }

        var page = await ListAsync($"city={city}&sortBy=lastName&sortDirection=desc&page=2&pageSize=2");

        Assert.Equal("Arndt", Assert.Single(page.Items).LastName);
        Assert.Equal(3, page.TotalCount);
        Assert.Equal(2, page.TotalPages);
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("pageSize=101")]
    [InlineData("sortBy=unknown")]
    public async Task List_with_invalid_parameters_returns_400(string query) =>
        await AssertProblemAsync(await _client.GetAsync($"{Url}?{query}"), HttpStatusCode.BadRequest);

    [Fact]
    public async Task Put_replaces_the_address()
    {
        var created = await CreateAsync();
        var body = NewAddress();
        body["LastName"] = "Meyer";
        body.Remove("Email");

        var response = await _client.PutAsJsonAsync($"{Url}/{created.Id}", body);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var loaded = await _client.GetFromJsonAsync<AddressResponse>($"{Url}/{created.Id}");
        Assert.Equal("Meyer", loaded!.LastName);
        Assert.Null(loaded.Email);
    }

    [Fact]
    public async Task Put_with_outdated_etag_returns_412()
    {
        var created = await CreateAsync();
        var url = $"{Url}/{created.Id}";
        var etag = (await _client.GetAsync(url)).Headers.ETag!;

        var first = await SendAsync(HttpMethod.Put, url, JsonContent.Create(NewAddress()), etag);
        var second = await SendAsync(HttpMethod.Put, url, JsonContent.Create(NewAddress()), etag);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        await AssertProblemAsync(second, HttpStatusCode.PreconditionFailed);
    }

    [Fact]
    public async Task Put_with_malformed_if_match_returns_400()
    {
        var created = await CreateAsync();

        var response = await SendAsync(
            HttpMethod.Put,
            $"{Url}/{created.Id}",
            JsonContent.Create(NewAddress()),
            new EntityTagHeaderValue("\"not-a-version\""));

        await AssertProblemAsync(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Patch_changes_sent_fields_and_null_removes_the_email()
    {
        var created = await CreateAsync();
        var patch = new StringContent(
            """{ "city": "Siegen", "email": null }""", Encoding.UTF8, "application/merge-patch+json");

        var response = await _client.PatchAsync($"{Url}/{created.Id}", patch);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var patched = await ReadAsync<AddressResponse>(response);
        Assert.Equal("Siegen", patched.City);
        Assert.Null(patched.Email);
        Assert.Equal(created.LastName, patched.LastName);
    }

    [Fact]
    public async Task Patch_cannot_remove_a_required_field()
    {
        var created = await CreateAsync();
        var patch = new StringContent("""{ "city": null }""", Encoding.UTF8, "application/merge-patch+json");

        await AssertProblemAsync(
            await _client.PatchAsync($"{Url}/{created.Id}", patch), HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Delete_returns_204_and_the_address_is_gone()
    {
        var city = UniqueCity();
        var created = await CreateAsync(city);
        var url = $"{Url}/{created.Id}";

        var response = await _client.DeleteAsync(url);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.DeleteAsync(url)).StatusCode);
        Assert.Empty((await ListAsync($"city={city}")).Items);
    }

    [Fact]
    public async Task Request_without_token_returns_401() =>
        await AssertProblemAsync(await factory.CreateClient().GetAsync(Url), HttpStatusCode.Unauthorized);

    [Fact]
    public async Task Delete_without_admin_role_returns_403()
    {
        var created = await CreateAsync();

        await AssertProblemAsync(
            await factory.CreateUserClient().DeleteAsync($"{Url}/{created.Id}"), HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task OpenApi_document_is_available_without_token()
    {
        var document = await factory.CreateClient().GetFromJsonAsync<JsonElement>("/openapi/v1.json");

        Assert.True(document.GetProperty("paths").TryGetProperty("/api/addresses/{id}", out _));
        Assert.True(document.GetProperty("components").GetProperty("securitySchemes").TryGetProperty("Bearer", out _));
    }

    private static Dictionary<string, string?> NewAddress() => new()
    {
        ["FirstName"] = "Anna",
        ["LastName"] = "Schmidt",
        ["Street"] = "Hauptstraße",
        ["HouseNumber"] = "12a",
        ["PostalCode"] = "57290",
        ["City"] = "Neunkirchen",
        ["Country"] = "Deutschland",
        ["Email"] = "anna@example.com"
    };

    // Tests share one database, so list tests use a city of their own.
    private static string UniqueCity() => $"City-{Guid.NewGuid():N}";

    private async Task<AddressResponse> CreateAsync(
        string city = "Neunkirchen", string postalCode = "57290", string lastName = "Schmidt")
    {
        var body = NewAddress();
        body["City"] = city;
        body["PostalCode"] = postalCode;
        body["LastName"] = lastName;

        var response = await _client.PostAsJsonAsync(Url, body);
        response.EnsureSuccessStatusCode();
        return await ReadAsync<AddressResponse>(response);
    }

    private async Task<PagedResponse<AddressResponse>> ListAsync(string query) =>
        (await _client.GetFromJsonAsync<PagedResponse<AddressResponse>>($"{Url}?{query}"))!;

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method, string url, HttpContent content, EntityTagHeaderValue ifMatch)
    {
        var request = new HttpRequestMessage(method, url) { Content = content };
        request.Headers.IfMatch.Add(ifMatch);
        return await _client.SendAsync(request);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>())!;

    private static async Task<JsonElement> AssertProblemAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await ReadAsync<JsonElement>(response);
        Assert.Equal((int)expected, problem.GetProperty("status").GetInt32());
        return problem;
    }
}
