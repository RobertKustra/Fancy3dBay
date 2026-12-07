namespace Fancy3DBay.Domain.Customers;

public interface ICustomerRepository
{
    Task<Customer?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<Customer?> GetByExternalIdAsync(string externalId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Customer>> ListAsync(CustomerStatus? status, CancellationToken cancellationToken);

    Task<IReadOnlyList<Customer>> ListByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    Task AddAsync(Customer customer, CancellationToken cancellationToken);
}
