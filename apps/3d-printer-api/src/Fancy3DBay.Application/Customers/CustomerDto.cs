using Fancy3DBay.Domain.Customers;

namespace Fancy3DBay.Application.Customers;

public sealed record CustomerDto(
    Guid Id,
    string Email,
    string DisplayName,
    CustomerStatus Status,
    DateTimeOffset RegisteredAt,
    DateTimeOffset? DecidedAt)
{
    public static CustomerDto From(Customer customer) => new(
        customer.Id,
        customer.Email,
        customer.DisplayName,
        customer.Status,
        customer.RegisteredAt,
        customer.DecidedAt);
}
