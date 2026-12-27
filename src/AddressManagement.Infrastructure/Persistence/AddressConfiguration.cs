using AddressManagement.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AddressManagement.Infrastructure.Persistence;

internal sealed class AddressConfiguration : IEntityTypeConfiguration<Address>
{
    public void Configure(EntityTypeBuilder<Address> builder)
    {
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();

        builder.Property(a => a.FirstName).HasMaxLength(AddressLimits.Name);
        builder.Property(a => a.LastName).HasMaxLength(AddressLimits.Name);
        builder.Property(a => a.Street).HasMaxLength(AddressLimits.Street);
        builder.Property(a => a.HouseNumber).HasMaxLength(AddressLimits.HouseNumber);
        builder.Property(a => a.PostalCode).HasMaxLength(AddressLimits.PostalCode);
        builder.Property(a => a.City).HasMaxLength(AddressLimits.City);
        builder.Property(a => a.Country).HasMaxLength(AddressLimits.Country);
        builder.Property(a => a.Email).HasMaxLength(AddressLimits.Email);

        builder.HasIndex(a => a.City);
        builder.HasIndex(a => a.PostalCode);

        // The InMemory provider cannot generate a SQL Server rowversion,
        // so the entity sets the value and EF Core only compares it.
        builder.Property(a => a.RowVersion).IsConcurrencyToken();

        // Soft delete: deleted addresses are invisible to every query.
        builder.HasQueryFilter(a => a.DeletedAt == null);
    }
}
