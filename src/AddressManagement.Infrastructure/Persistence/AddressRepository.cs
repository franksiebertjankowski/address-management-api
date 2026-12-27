using System.Linq.Expressions;
using AddressManagement.Application;
using AddressManagement.Application.Contracts;
using AddressManagement.Application.Exceptions;
using AddressManagement.Domain;
using Microsoft.EntityFrameworkCore;

namespace AddressManagement.Infrastructure.Persistence;

public sealed class AddressRepository(AddressDbContext dbContext) : IAddressRepository
{
    public Task<Address?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Addresses.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

    public async Task<(IReadOnlyList<Address> Items, int TotalCount)> SearchAsync(
        AddressListQuery query, CancellationToken cancellationToken)
    {
        var addresses = dbContext.Addresses.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.City))
        {
            var city = query.City.Trim().ToLower();
            addresses = addresses.Where(a => a.City.ToLower() == city);
        }

        if (!string.IsNullOrWhiteSpace(query.PostalCode))
        {
            var postalCode = query.PostalCode.Trim();
            addresses = addresses.Where(a => a.PostalCode == postalCode);
        }

        var totalCount = await addresses.CountAsync(cancellationToken);

        var items = await Sort(addresses, query)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public void Add(Address address) => dbContext.Addresses.Add(address);

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ConcurrentUpdateException(exception);
        }
    }

    private static IQueryable<Address> Sort(IQueryable<Address> addresses, AddressListQuery query)
    {
        Expression<Func<Address, string>> sortKey = query.SortBy switch
        {
            AddressSortField.FirstName => a => a.FirstName,
            AddressSortField.City => a => a.City,
            AddressSortField.PostalCode => a => a.PostalCode,
            AddressSortField.Country => a => a.Country,
            _ => a => a.LastName
        };

        var sorted = query.SortDirection == SortDirection.Asc
            ? addresses.OrderBy(sortKey)
            : addresses.OrderByDescending(sortKey);

        // The id makes the order unique. Without it, equal values could move between pages.
        return sorted.ThenBy(a => a.Id);
    }
}
