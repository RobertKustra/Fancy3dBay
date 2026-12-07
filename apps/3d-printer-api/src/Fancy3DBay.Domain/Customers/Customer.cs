namespace Fancy3DBay.Domain.Customers;

public sealed class Customer
{
    // Required by EF Core materialization; keeps the entity free of persistence attributes.
    private Customer() { }

    public Guid Id { get; private set; }

    /// <summary>Subject claim of the identity provider user.</summary>
    public string ExternalId { get; private set; } = string.Empty;

    public string Email { get; private set; } = string.Empty;

    public string DisplayName { get; private set; } = string.Empty;

    public CustomerStatus Status { get; private set; }

    public DateTimeOffset RegisteredAt { get; private set; }

    public DateTimeOffset? DecidedAt { get; private set; }

    public static Customer Register(Guid id, string externalId, string email, string displayName, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(externalId);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        return new Customer
        {
            Id = id,
            ExternalId = externalId,
            Email = email,
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? email : displayName,
            Status = CustomerStatus.Pending,
            RegisteredAt = now,
        };
    }

    public void Approve(DateTimeOffset now) => Decide(CustomerStatus.Approved, now);

    public void Reject(DateTimeOffset now) => Decide(CustomerStatus.Rejected, now);

    private void Decide(CustomerStatus decision, DateTimeOffset now)
    {
        if (Status != CustomerStatus.Pending)
        {
            throw new DomainException($"Customer is already {Status}; only pending registrations can be decided.");
        }

        Status = decision;
        DecidedAt = now;
    }
}
