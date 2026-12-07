using Fancy3DBay.Domain.Customers;
using Fancy3DBay.Domain.PrintJobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Fancy3DBay.Infrastructure.Persistence.Configurations;

internal sealed class PrintJobConfiguration : IEntityTypeConfiguration<PrintJob>
{
    public void Configure(EntityTypeBuilder<PrintJob> builder)
    {
        builder.ToTable("print_jobs");

        builder.HasKey(j => j.Id);
        builder.Property(j => j.Id).ValueGeneratedNever();

        builder.Property(j => j.Title).HasMaxLength(PrintJob.MaxTitleLength).IsRequired();
        builder.Property(j => j.Notes).HasMaxLength(PrintJob.MaxNotesLength);
        builder.Property(j => j.RejectionReason).HasMaxLength(PrintJob.MaxNotesLength);
        builder.Property(j => j.Status).HasConversion<string>().HasMaxLength(20);

        builder.HasOne<Customer>().WithMany().HasForeignKey(j => j.CustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(j => j.CustomerId);
        builder.HasIndex(j => new { j.Status, j.SubmittedAt });

        builder.OwnsOne(j => j.Model, model =>
        {
            model.Property(m => m.StorageKey).HasMaxLength(200).IsRequired();
            model.Property(m => m.OriginalFileName).HasMaxLength(255).IsRequired();
            model.Property(m => m.ContentType).HasMaxLength(100).IsRequired();
            model.Property(m => m.Sha256).HasMaxLength(64).IsRequired();
        });
        builder.Navigation(j => j.Model).IsRequired();

        // PostgreSQL system column; makes concurrent status changes fail instead of overwriting.
        builder.Property<uint>("xmin").IsRowVersion();
    }
}
