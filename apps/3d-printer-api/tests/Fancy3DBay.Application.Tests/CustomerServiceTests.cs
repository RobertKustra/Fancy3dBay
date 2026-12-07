using Fancy3DBay.Domain.Customers;

namespace Fancy3DBay.Application.Tests;

public class CustomerServiceTests
{
    [Fact]
    public async Task First_login_creates_pending_customer_and_repeat_is_idempotent()
    {
        var fixture = new Fixture();

        var first = await fixture.CustomerService.RegisterCurrentUserAsync(TestContext.Current.CancellationToken);
        var second = await fixture.CustomerService.RegisterCurrentUserAsync(TestContext.Current.CancellationToken);

        Assert.Equal(CustomerStatus.Pending, first.Status);
        Assert.Equal(first.Id, second.Id);
        Assert.Single(fixture.Customers.Items);
    }

    [Fact]
    public async Task Customer_cannot_approve_registrations()
    {
        var fixture = new Fixture();
        var pending = fixture.AddCustomer("sub-bob", CustomerStatus.Pending);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            fixture.CustomerService.ApproveAsync(pending.Id, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Operator_approves_pending_customer()
    {
        var fixture = new Fixture();
        fixture.User.IsOperator = true;
        var pending = fixture.AddCustomer("sub-bob", CustomerStatus.Pending);

        var result = await fixture.CustomerService.ApproveAsync(pending.Id, TestContext.Current.CancellationToken);

        Assert.Equal(CustomerStatus.Approved, result.Status);
    }

    [Fact]
    public async Task Unknown_customer_is_not_found()
    {
        var fixture = new Fixture();
        fixture.User.IsOperator = true;

        await Assert.ThrowsAsync<NotFoundException>(() =>
            fixture.CustomerService.RejectAsync(Guid.NewGuid(), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Listing_pending_customers_is_operator_only()
    {
        var fixture = new Fixture();
        fixture.AddCustomer("sub-bob", CustomerStatus.Pending);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            fixture.CustomerService.ListAsync(CustomerStatus.Pending, TestContext.Current.CancellationToken));

        fixture.User.IsOperator = true;
        var list = await fixture.CustomerService.ListAsync(CustomerStatus.Pending, TestContext.Current.CancellationToken);

        Assert.Single(list);
    }
}
