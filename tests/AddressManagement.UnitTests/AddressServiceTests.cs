using AddressManagement.Application;
using AddressManagement.Application.Contracts;
using AddressManagement.Application.Exceptions;
using AddressManagement.Domain;
using Microsoft.Extensions.Logging.Abstractions;

namespace AddressManagement.UnitTests;

public sealed class AddressServiceTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 4, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeAddressRepository _repository = new();
    private readonly AddressService _service;

    public AddressServiceTests() =>
        _service = new AddressService(_repository, new FixedTimeProvider(Now), NullLogger<AddressService>.Instance);

    [Fact]
    public async Task Create_stores_address_and_returns_it_with_new_id()
    {
        var response = await _service.CreateAsync(
            new CreateAddressRequest
            {
                FirstName = "Anna",
                LastName = "Schmidt",
                Street = "Hauptstraße",
                HouseNumber = "12a",
                PostalCode = "57290",
                City = "Neunkirchen",
                Country = "Deutschland",
                Email = "anna@example.com"
            },
            CancellationToken.None);

        var stored = Assert.Single(_repository.Addresses);
        Assert.Equal(1, _repository.SaveCount);
        Assert.NotEqual(Guid.Empty, response.Id);
        Assert.Equal(stored.Id, response.Id);
        Assert.Equal("Anna", stored.FirstName);
        Assert.Equal("12a", stored.HouseNumber);
        Assert.Equal("anna@example.com", stored.Email);
    }

    [Fact]
    public async Task GetById_returns_the_stored_address()
    {
        var address = Store();

        var response = await _service.GetByIdAsync(address.Id, CancellationToken.None);

        Assert.Equal(address.Id, response.Id);
        Assert.Equal(address.City, response.City);
        Assert.Equal(address.RowVersion, response.RowVersion);
    }

    [Fact]
    public async Task GetById_throws_for_unknown_id() =>
        await Assert.ThrowsAsync<AddressNotFoundException>(
            () => _service.GetByIdAsync(Guid.NewGuid(), CancellationToken.None));

    [Fact]
    public async Task Search_returns_the_requested_page_and_the_total_count()
    {
        for (var i = 0; i < 5; i++)
        {
            Store();
        }

        var result = await _service.SearchAsync(
            new AddressListQuery { Page = 3, PageSize = 2 }, CancellationToken.None);

        Assert.Single(result.Items);
        Assert.Equal(5, result.TotalCount);
        Assert.Equal(3, result.TotalPages);
    }

    [Fact]
    public async Task Update_replaces_all_fields_and_changes_the_version()
    {
        var address = Store();
        var oldVersion = address.RowVersion;

        var response = await _service.UpdateAsync(
            address.Id, UpdateRequest(), expectedVersion: null, CancellationToken.None);

        Assert.Equal("Berlin", response.City);
        Assert.Null(response.Email);
        Assert.NotEqual(oldVersion, response.RowVersion);
        Assert.Equal(1, _repository.SaveCount);
    }

    [Fact]
    public async Task Update_throws_for_unknown_id() =>
        await Assert.ThrowsAsync<AddressNotFoundException>(
            () => _service.UpdateAsync(Guid.NewGuid(), UpdateRequest(), null, CancellationToken.None));

    [Fact]
    public async Task Update_with_current_version_succeeds()
    {
        var address = Store();

        var response = await _service.UpdateAsync(
            address.Id, UpdateRequest(), address.RowVersion, CancellationToken.None);

        Assert.Equal("Berlin", response.City);
    }

    [Fact]
    public async Task Update_with_outdated_version_changes_nothing()
    {
        var address = Store();

        await Assert.ThrowsAsync<VersionMismatchException>(
            () => _service.UpdateAsync(address.Id, UpdateRequest(), Guid.NewGuid(), CancellationToken.None));

        Assert.Equal("Neunkirchen", address.City);
        Assert.Equal(0, _repository.SaveCount);
    }

    [Fact]
    public async Task Patch_changes_only_the_sent_fields()
    {
        var address = Store();

        var response = await _service.PatchAsync(
            address.Id, new PatchAddressRequest { City = "Siegen" }, null, CancellationToken.None);

        Assert.Equal("Siegen", response.City);
        Assert.Equal("Schmidt", response.LastName);
        Assert.Equal("anna@example.com", response.Email);
    }

    [Fact]
    public async Task Patch_with_explicit_null_removes_the_email()
    {
        var address = Store();

        var response = await _service.PatchAsync(
            address.Id, new PatchAddressRequest { Email = null }, null, CancellationToken.None);

        Assert.Null(response.Email);
    }

    [Fact]
    public async Task Delete_marks_the_address_as_deleted_but_keeps_it()
    {
        var address = Store();

        await _service.DeleteAsync(address.Id, null, CancellationToken.None);

        Assert.Equal(Now, address.DeletedAt);
        Assert.Contains(address, _repository.Addresses);
        Assert.Equal(1, _repository.SaveCount);
    }

    [Fact]
    public async Task Delete_throws_for_unknown_id() =>
        await Assert.ThrowsAsync<AddressNotFoundException>(
            () => _service.DeleteAsync(Guid.NewGuid(), null, CancellationToken.None));

    private Address Store()
    {
        var address = Address.Create(new AddressData(
            "Anna", "Schmidt", "Hauptstraße", "12a", "57290", "Neunkirchen", "Deutschland", "anna@example.com"));
        _repository.Addresses.Add(address);
        return address;
    }

    private static UpdateAddressRequest UpdateRequest() => new()
    {
        FirstName = "Anna",
        LastName = "Meyer",
        Street = "Lindenallee",
        HouseNumber = "3",
        PostalCode = "10115",
        City = "Berlin",
        Country = "Deutschland"
    };

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
