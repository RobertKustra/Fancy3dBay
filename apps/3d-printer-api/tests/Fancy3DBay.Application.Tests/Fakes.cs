using Fancy3DBay.Application.Abstractions;
using Fancy3DBay.Domain;
using Fancy3DBay.Domain.Customers;
using Fancy3DBay.Domain.PrintJobs;
using System.Security.Cryptography;

namespace Fancy3DBay.Application.Tests;

internal sealed class FakeUser : ICurrentUser
{
    public string ExternalId { get; set; } = "sub-anna";

    public string Email { get; set; } = "anna@example.com";

    public string DisplayName { get; set; } = "Anna";

    public bool IsOperator { get; set; }
}

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

internal sealed class InMemoryCustomerRepository : ICustomerRepository
{
    public List<Customer> Items { get; } = [];

    public Task<Customer?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Items.FirstOrDefault(c => c.Id == id));

    public Task<Customer?> GetByExternalIdAsync(string externalId, CancellationToken cancellationToken) =>
        Task.FromResult(Items.FirstOrDefault(c => c.ExternalId == externalId));

    public Task<IReadOnlyList<Customer>> ListAsync(CustomerStatus? status, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Customer>>([.. Items.Where(c => status is null || c.Status == status)]);

    public Task<IReadOnlyList<Customer>> ListByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Customer>>([.. Items.Where(c => ids.Contains(c.Id))]);

    public Task AddAsync(Customer customer, CancellationToken cancellationToken)
    {
        Items.Add(customer);
        return Task.CompletedTask;
    }
}

internal sealed class InMemoryPrintJobRepository : IPrintJobRepository
{
    public List<PrintJob> Items { get; } = [];

    public Task<PrintJob?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Items.FirstOrDefault(j => j.Id == id));

    public Task<IReadOnlyList<PrintJob>> ListByCustomerAsync(Guid customerId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PrintJob>>([.. Items.Where(j => j.CustomerId == customerId)]);

    public Task<IReadOnlyList<PrintJob>> ListOpenAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PrintJob>>(
            [.. Items.Where(j => j.Status is PrintJobStatus.Submitted or PrintJobStatus.Accepted)]);

    public Task AddAsync(PrintJob job, CancellationToken cancellationToken)
    {
        Items.Add(job);
        return Task.CompletedTask;
    }
}

internal sealed class InMemoryFileStorage : IFileStorage
{
    public Dictionary<string, byte[]> Files { get; } = [];

    public async Task<StoredFile> SaveAsync(string key, Stream content, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        var bytes = buffer.ToArray();
        Files[key] = bytes;

        return new StoredFile(bytes.Length, Convert.ToHexStringLower(SHA256.HashData(bytes)));
    }

    public Task<Stream> OpenReadAsync(string key, CancellationToken cancellationToken) =>
        Files.TryGetValue(key, out var bytes)
            ? Task.FromResult<Stream>(new MemoryStream(bytes))
            : throw new FileNotFoundException(key);

    public Task DeleteAsync(string key, CancellationToken cancellationToken)
    {
        Files.Remove(key);
        return Task.CompletedTask;
    }
}
