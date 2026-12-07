using Fancy3DBay.Application.Customers;
using Fancy3DBay.Domain.Customers;

namespace Fancy3DBay.Api.Endpoints;

internal static class CustomerEndpoints
{
    public static void MapCustomerEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/customers").WithTags("Customers");

        // Called after every login; creates the pending registration the first time.
        group.MapPut("/me", (CustomerService service, CancellationToken ct) => service.RegisterCurrentUserAsync(ct));

        group.MapGet("/", (CustomerStatus? status, CustomerService service, CancellationToken ct) =>
            service.ListAsync(status, ct));

        group.MapPost("/{id:guid}/approve", (Guid id, CustomerService service, CancellationToken ct) =>
            service.ApproveAsync(id, ct));

        group.MapPost("/{id:guid}/reject", (Guid id, CustomerService service, CancellationToken ct) =>
            service.RejectAsync(id, ct));
    }
}
