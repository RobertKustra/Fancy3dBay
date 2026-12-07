using System.Security.Claims;
using System.Text.Json;

namespace Fancy3DBay.Api.Security;

/// <summary>Keycloak puts realm roles in a nested `realm_access.roles` claim; the API authorizes on flat `role` claims.</summary>
public static class KeycloakRoleClaims
{
    private const string RealmAccessClaim = "realm_access";

    public static void AddRealmRoles(ClaimsIdentity identity)
    {
        var json = identity.FindFirst(RealmAccessClaim)?.Value;
        if (json is null)
        {
            return;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            if (!document.RootElement.TryGetProperty("roles", out var roles) || roles.ValueKind != JsonValueKind.Array)
            {
                return;
            }

            foreach (var role in roles.EnumerateArray().Where(r => r.ValueKind == JsonValueKind.String))
            {
                identity.AddClaim(new Claim(identity.RoleClaimType, role.GetString()!));
            }
        }
        catch (JsonException)
        {
            // A malformed claim grants no roles.
        }
    }
}
