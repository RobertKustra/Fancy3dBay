using Fancy3DBay.Domain.Customers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Fancy3DBay.Infrastructure.Persistence.Configurations;

internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("customers");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();

        builder.Property(c => c.ExternalId).HasMaxLength(200).IsRequired();
        builder.HasIndex(c => c.ExternalId).IsUnique();

        builder.Property(c => c.Email).HasMaxLength(320).IsRequired();
        builder.Property(c => c.DisplayName).HasMaxLength(200).IsRequired();
        builder.Property(c => c.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(c => c.Status);

        // PostgreSQL system column; makes concurrent decisions on one customer fail instead of overwriting.
        builder.Property<uint>("xmin").IsRowVersion();
    }
}
