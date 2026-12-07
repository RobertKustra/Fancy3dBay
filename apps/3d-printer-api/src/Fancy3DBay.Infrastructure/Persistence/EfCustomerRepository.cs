using Fancy3DBay.Domain.Customers;
using Microsoft.EntityFrameworkCore;

namespace Fancy3DBay.Infrastructure.Persistence;

internal sealed class EfCustomerRepository(AppDbContext db) : ICustomerRepository
{
    public Task<Customer?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.Customers.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task<Customer?> GetByExternalIdAsync(string externalId, CancellationToken cancellationToken) =>
        db.Customers.FirstOrDefaultAsync(c => c.ExternalId == externalId, cancellationToken);

    public async Task<IReadOnlyList<Customer>> ListAsync(CustomerStatus? status, CancellationToken cancellationToken) =>
        await db.Customers
            .AsNoTracking()
            .Where(c => status == null || c.Status == status)
            .OrderBy(c => c.RegisteredAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Customer>> ListByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) =>
        await db.Customers.AsNoTracking().Where(c => ids.Contains(c.Id)).ToListAsync(cancellationToken);

    public async Task AddAsync(Customer customer, CancellationToken cancellationToken) =>
        await db.Customers.AddAsync(customer, cancellationToken);
}
