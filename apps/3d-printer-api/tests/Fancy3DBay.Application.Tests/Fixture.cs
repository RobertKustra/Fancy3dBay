using Fancy3DBay.Application.Customers;
using Fancy3DBay.Application.PrintJobs;
using Fancy3DBay.Domain.Customers;
using Microsoft.Extensions.Time.Testing;

namespace Fancy3DBay.Application.Tests;

/// <summary>Wires the application services to in-memory fakes; services read the mutable <see cref="User"/> per call.</summary>
internal sealed class Fixture(long maxSizeBytes = 1024 * 1024)
{
    public FakeUser User { get; } = new();

    public InMemoryCustomerRepository Customers { get; } = new();

    public InMemoryPrintJobRepository Jobs { get; } = new();

    public InMemoryFileStorage Storage { get; } = new();

    public FakeTimeProvider Time { get; } = new(new DateTimeOffset(2026, 12, 7, 10, 0, 0, TimeSpan.Zero));

    public CustomerService CustomerService => new(Customers, new FakeUnitOfWork(), User, Time);

    public PrintJobService PrintJobService => new(
        Jobs, Customers, Storage, new FakeUnitOfWork(), User, new ModelUploadOptions { MaxSizeBytes = maxSizeBytes }, Time);

    public Customer AddCustomer(string externalId, CustomerStatus status)
    {
        var customer = Customer.Register(Guid.NewGuid(), externalId, $"{externalId}@example.com", externalId, Time.GetUtcNow());
        if (status == CustomerStatus.Approved)
        {
            customer.Approve(Time.GetUtcNow());
        }
        else if (status == CustomerStatus.Rejected)
        {
            customer.Reject(Time.GetUtcNow());
        }

        Customers.Items.Add(customer);
        return customer;
    }

    public static MemoryStream BinaryStl(int size = 200) => new(new byte[size]);
}
