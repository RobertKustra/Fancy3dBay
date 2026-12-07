using Fancy3DBay.Application.Abstractions;
using Fancy3DBay.Domain;
using Fancy3DBay.Domain.Customers;

namespace Fancy3DBay.Application.Customers;

public sealed class CustomerService(
    ICustomerRepository customers,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider time)
{
    /// <summary>Creates the pending registration on first login; later calls return the existing record.</summary>
    public async Task<CustomerDto> RegisterCurrentUserAsync(CancellationToken cancellationToken)
    {
        var existing = await customers.GetByExternalIdAsync(currentUser.ExternalId, cancellationToken);
        if (existing is not null)
        {
            return CustomerDto.From(existing);
        }

        var customer = Customer.Register(
            Guid.CreateVersion7(), currentUser.ExternalId, currentUser.Email, currentUser.DisplayName, time.GetUtcNow());

        try
        {
            await customers.AddAsync(customer, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (PersistenceConflictException)
        {
            // A parallel first request registered the same user; return that record.
            var winner = await customers.GetByExternalIdAsync(currentUser.ExternalId, cancellationToken)
                ?? throw new InvalidOperationException("Customer vanished after a registration conflict.");
            return CustomerDto.From(winner);
        }

        return CustomerDto.From(customer);
    }

    public async Task<IReadOnlyList<CustomerDto>> ListAsync(CustomerStatus? status, CancellationToken cancellationToken)
    {
        currentUser.RequireOperator();

        var found = await customers.ListAsync(status, cancellationToken);
        return [.. found.Select(CustomerDto.From)];
    }

    public Task<CustomerDto> ApproveAsync(Guid id, CancellationToken cancellationToken) =>
        DecideAsync(id, customer => customer.Approve(time.GetUtcNow()), cancellationToken);

    public Task<CustomerDto> RejectAsync(Guid id, CancellationToken cancellationToken) =>
        DecideAsync(id, customer => customer.Reject(time.GetUtcNow()), cancellationToken);

    private async Task<CustomerDto> DecideAsync(Guid id, Action<Customer> decision, CancellationToken cancellationToken)
    {
        currentUser.RequireOperator();

        var customer = await customers.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Customer not found.");

        decision(customer);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return CustomerDto.From(customer);
    }
}
