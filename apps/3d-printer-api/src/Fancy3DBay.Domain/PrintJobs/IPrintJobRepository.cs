namespace Fancy3DBay.Domain.PrintJobs;

public interface IPrintJobRepository
{
    Task<PrintJob?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<PrintJob>> ListByCustomerAsync(Guid customerId, CancellationToken cancellationToken);

    /// <summary>Jobs still waiting for the operator, oldest first.</summary>
    Task<IReadOnlyList<PrintJob>> ListOpenAsync(CancellationToken cancellationToken);

    Task AddAsync(PrintJob job, CancellationToken cancellationToken);
}
