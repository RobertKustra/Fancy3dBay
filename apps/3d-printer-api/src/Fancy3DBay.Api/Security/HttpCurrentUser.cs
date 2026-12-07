using System.Security.Claims;
using Fancy3DBay.Application;
using Fancy3DBay.Application.Abstractions;

namespace Fancy3DBay.Api.Security;

internal sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal Principal =>
        accessor.HttpContext?.User ?? throw new InvalidOperationException("There is no active HTTP request.");

    public string ExternalId =>
        Principal.FindFirstValue("sub") ?? throw new ForbiddenException("The access token has no subject.");

    public string Email =>
        Principal.FindFirstValue("email") ?? throw new InvalidRequestException("The access token has no email claim.");

    public string DisplayName =>
        Principal.FindFirstValue("name") ?? Principal.FindFirstValue("preferred_username") ?? string.Empty;

    public bool IsOperator => Principal.IsInRole(Roles.Operator);
}

internal static class Roles
{
    public const string Operator = "operator";
}
