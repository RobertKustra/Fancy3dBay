using Fancy3DBay.Domain.PrintJobs;
using Microsoft.EntityFrameworkCore;

namespace Fancy3DBay.Infrastructure.Persistence;

internal sealed class EfPrintJobRepository(AppDbContext db) : IPrintJobRepository
{
    public Task<PrintJob?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.PrintJobs.FirstOrDefaultAsync(j => j.Id == id, cancellationToken);

    public async Task<IReadOnlyList<PrintJob>> ListByCustomerAsync(Guid customerId, CancellationToken cancellationToken) =>
        await db.PrintJobs
            .AsNoTracking()
            .Where(j => j.CustomerId == customerId)
            .OrderByDescending(j => j.SubmittedAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<PrintJob>> ListOpenAsync(CancellationToken cancellationToken) =>
        await db.PrintJobs
            .AsNoTracking()
            .Where(j => j.Status == PrintJobStatus.Submitted || j.Status == PrintJobStatus.Accepted)
            .OrderBy(j => j.SubmittedAt)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(PrintJob job, CancellationToken cancellationToken) =>
        await db.PrintJobs.AddAsync(job, cancellationToken);
}
