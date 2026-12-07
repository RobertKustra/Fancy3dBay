using Fancy3DBay.Domain.Customers;

namespace Fancy3DBay.Domain.Tests;

public class CustomerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 10, 0, 0, TimeSpan.Zero);

    private static Customer NewCustomer() =>
        Customer.Register(Guid.NewGuid(), "kc-sub-1", "anna@example.com", "Anna", Now);

    [Fact]
    public void New_customer_is_pending()
    {
        var customer = NewCustomer();

        Assert.Equal(CustomerStatus.Pending, customer.Status);
        Assert.Null(customer.DecidedAt);
    }

    [Fact]
    public void Display_name_falls_back_to_email()
    {
        var customer = Customer.Register(Guid.NewGuid(), "kc-sub-1", "anna@example.com", " ", Now);

        Assert.Equal("anna@example.com", customer.DisplayName);
    }

    [Fact]
    public void Approve_activates_pending_customer()
    {
        var customer = NewCustomer();

        customer.Approve(Now.AddHours(1));

        Assert.Equal(CustomerStatus.Approved, customer.Status);
        Assert.Equal(Now.AddHours(1), customer.DecidedAt);
    }

    [Fact]
    public void Reject_marks_pending_customer_rejected()
    {
        var customer = NewCustomer();

        customer.Reject(Now);

        Assert.Equal(CustomerStatus.Rejected, customer.Status);
    }

    [Fact]
    public void Decided_customer_cannot_be_decided_again()
    {
        var customer = NewCustomer();
        customer.Approve(Now);

        Assert.Throws<DomainException>(() => customer.Reject(Now));
        Assert.Throws<DomainException>(() => customer.Approve(Now));
    }
}
