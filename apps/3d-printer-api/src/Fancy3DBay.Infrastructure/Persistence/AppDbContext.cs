using Fancy3DBay.Domain;
using Fancy3DBay.Domain.Customers;
using Fancy3DBay.Domain.PrintJobs;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Fancy3DBay.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IUnitOfWork
{
    private const string UniqueViolation = "23505";

    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<PrintJob> PrintJobs => Set<PrintJob>();

    async Task IUnitOfWork.SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is DbUpdateConcurrencyException
            || ex is DbUpdateException { InnerException: PostgresException { SqlState: UniqueViolation } })
        {
            // Drop the failed entries so the caller can re-read the winning state on the same context.
            ChangeTracker.Clear();
            throw new PersistenceConflictException("The data was changed by another request.", ex);
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
}
