using AddressManagement.Domain;
using Microsoft.EntityFrameworkCore;

namespace AddressManagement.Infrastructure.Persistence;

public sealed class AddressDbContext(DbContextOptions<AddressDbContext> options) : DbContext(options)
{
    public DbSet<Address> Addresses => Set<Address>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AddressDbContext).Assembly);
}
