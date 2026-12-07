using System.Net;
using Fancy3DBay.Application.Customers;
using Fancy3DBay.Domain.Customers;

namespace Fancy3DBay.Api.Tests;

/// <summary>Checks the pieces that only a real identity provider can prove: signature, audience and role mapping.</summary>
public class KeycloakAuthenticationTests(KeycloakApiFactory factory) : IClassFixture<KeycloakApiFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Request_without_a_token_is_unauthorized()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/print-jobs/mine", Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Tampered_token_is_unauthorized()
    {
        var token = await factory.GetAccessTokenAsync(KeycloakApiFactory.CustomerUser);
        using var client = factory.CreateClientWithToken(token[..^4] + "AAAA");

        var response = await client.GetAsync("/api/print-jobs/mine", Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Token_issued_for_another_audience_is_unauthorized()
    {
        var token = await factory.GetAccessTokenAsync(KeycloakApiFactory.CustomerUser, KeycloakApiFactory.ClientWithoutAudience);
        using var client = factory.CreateClientWithToken(token);

        var response = await client.GetAsync("/api/print-jobs/mine", Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task First_login_registers_a_pending_customer_from_token_claims()
    {
        var token = await factory.GetAccessTokenAsync(KeycloakApiFactory.CustomerUser);
        using var client = factory.CreateClientWithToken(token);

        var response = await client.PutAsync("/api/customers/me", null, Ct);

        var customer = await response.ReadAsAsync<CustomerDto>(Ct);
        Assert.Equal(CustomerStatus.Pending, customer.Status);
        Assert.Equal(KeycloakApiFactory.CustomerUser, customer.Email);
        Assert.Equal("Anna Customer", customer.DisplayName);
    }

    [Fact]
    public async Task Customer_without_the_operator_role_is_forbidden_from_operator_endpoints()
    {
        var token = await factory.GetAccessTokenAsync(KeycloakApiFactory.CustomerUser);
        using var client = factory.CreateClientWithToken(token);

        var response = await client.GetAsync("/api/print-jobs/queue", Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Realm_operator_role_unlocks_operator_endpoints()
    {
        var token = await factory.GetAccessTokenAsync(KeycloakApiFactory.OperatorUser);
        using var client = factory.CreateClientWithToken(token);

        var response = await client.GetAsync("/api/print-jobs/queue", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Operator_approves_a_registration_end_to_end()
    {
        // Own user: approval changes state that the first-login test expects to find pending.
        using var customer = factory.CreateClientWithToken(await factory.GetAccessTokenAsync(KeycloakApiFactory.SecondCustomerUser));
        using var op = factory.CreateClientWithToken(await factory.GetAccessTokenAsync(KeycloakApiFactory.OperatorUser));
        var registered = await (await customer.PutAsync("/api/customers/me", null, Ct)).ReadAsAsync<CustomerDto>(Ct);

        var approved = await (await op.PostAsync($"/api/customers/{registered.Id}/approve", null, Ct)).ReadAsAsync<CustomerDto>(Ct);

        Assert.Equal(CustomerStatus.Approved, approved.Status);
    }
}
