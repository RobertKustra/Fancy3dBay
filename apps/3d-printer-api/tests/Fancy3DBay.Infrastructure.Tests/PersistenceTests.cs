using Fancy3DBay.Domain;
using Fancy3DBay.Domain.Customers;
using Fancy3DBay.Domain.PrintJobs;
using Fancy3DBay.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fancy3DBay.Infrastructure.Tests;

[Collection(PostgresCollection.Name)]
public class PersistenceTests(PostgresFixture postgres)
{
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 10, 0, 0, TimeSpan.Zero);
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static Customer NewCustomer(string? externalId = null) =>
        Customer.Register(Guid.CreateVersion7(), externalId ?? $"sub-{Guid.NewGuid():N}", "anna@example.com", "Anna", Now);

    private static PrintJob NewJob(Guid customerId, DateTimeOffset submittedAt) => PrintJob.Submit(
        Guid.CreateVersion7(),
        customerId,
        "Dragon",
        "Please use PLA",
        new ModelFile($"models/{Guid.NewGuid():N}", "dragon.stl", "model/stl", 2048, new string('b', 64)),
        submittedAt);

    private async Task<Customer> SaveCustomerAsync(Customer customer)
    {
        await using var db = postgres.CreateContext();
        await db.Customers.AddAsync(customer, Ct);
        await ((IUnitOfWork)db).SaveChangesAsync(Ct);
        return customer;
    }

    [Fact]
    public async Task Customer_round_trips_through_the_database()
    {
        var saved = await SaveCustomerAsync(NewCustomer());

        await using var db = postgres.CreateContext();
        var loaded = await new EfCustomerRepository(db).GetByExternalIdAsync(saved.ExternalId, Ct);

        Assert.NotNull(loaded);
        Assert.Equal(saved.Id, loaded.Id);
        Assert.Equal(CustomerStatus.Pending, loaded.Status);
        Assert.Equal(Now, loaded.RegisteredAt);
    }

    [Fact]
    public async Task Registering_the_same_external_id_twice_is_a_conflict()
    {
        var first = await SaveCustomerAsync(NewCustomer());

        await Assert.ThrowsAsync<PersistenceConflictException>(() => SaveCustomerAsync(NewCustomer(first.ExternalId)));
    }

    [Fact]
    public async Task Print_job_keeps_its_model_metadata()
    {
        var customer = await SaveCustomerAsync(NewCustomer());
        var job = NewJob(customer.Id, Now);

        await using (var db = postgres.CreateContext())
        {
            await new EfPrintJobRepository(db).AddAsync(job, Ct);
            await ((IUnitOfWork)db).SaveChangesAsync(Ct);
        }

        await using var read = postgres.CreateContext();
        var loaded = await new EfPrintJobRepository(read).GetByIdAsync(job.Id, Ct);

        Assert.NotNull(loaded);
        Assert.Equal(job.Model, loaded.Model);
        Assert.Equal(PrintJobStatus.Submitted, loaded.Status);
        Assert.Equal("Please use PLA", loaded.Notes);
    }

    [Fact]
    public async Task Open_queue_is_oldest_first_and_excludes_finished_jobs()
    {
        var customer = await SaveCustomerAsync(NewCustomer());
        var older = NewJob(customer.Id, Now.AddDays(-2));
        var newer = NewJob(customer.Id, Now.AddDays(-1));
        var printed = NewJob(customer.Id, Now.AddDays(-3));
        printed.Accept(Now);
        printed.MarkPrinted(Now);

        await using (var db = postgres.CreateContext())
        {
            await db.PrintJobs.AddRangeAsync([newer, printed, older], Ct);
            await ((IUnitOfWork)db).SaveChangesAsync(Ct);
        }

        await using var read = postgres.CreateContext();
        var open = await new EfPrintJobRepository(read).ListOpenAsync(Ct);

        var ours = open.Where(j => j.CustomerId == customer.Id).Select(j => j.Id).ToList();
        Assert.Equal([older.Id, newer.Id], ours);
    }

    [Fact]
    public async Task Concurrent_status_changes_conflict_instead_of_overwriting()
    {
        var customer = await SaveCustomerAsync(NewCustomer());
        var job = NewJob(customer.Id, Now);
        await using (var db = postgres.CreateContext())
        {
            await db.PrintJobs.AddAsync(job, Ct);
            await ((IUnitOfWork)db).SaveChangesAsync(Ct);
        }

        await using var first = postgres.CreateContext();
        await using var second = postgres.CreateContext();
        var firstCopy = await first.PrintJobs.SingleAsync(j => j.Id == job.Id, Ct);
        var secondCopy = await second.PrintJobs.SingleAsync(j => j.Id == job.Id, Ct);

        firstCopy.Accept(Now);
        await ((IUnitOfWork)first).SaveChangesAsync(Ct);

        secondCopy.Reject("Duplicate", Now);
        await Assert.ThrowsAsync<PersistenceConflictException>(() => ((IUnitOfWork)second).SaveChangesAsync(Ct));
    }

    [Fact]
    public async Task Job_for_an_unknown_customer_is_refused()
    {
        var job = NewJob(Guid.NewGuid(), Now);

        await using var db = postgres.CreateContext();
        await db.PrintJobs.AddAsync(job, Ct);

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));
    }
}
