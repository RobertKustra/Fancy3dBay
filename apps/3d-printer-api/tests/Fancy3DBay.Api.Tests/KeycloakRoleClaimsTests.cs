using System.Security.Claims;
using Fancy3DBay.Api.Security;

namespace Fancy3DBay.Api.Tests;

public class KeycloakRoleClaimsTests
{
    private static ClaimsIdentity IdentityWith(string? realmAccess)
    {
        var identity = new ClaimsIdentity("test", "name", "role");
        if (realmAccess is not null)
        {
            identity.AddClaim(new Claim("realm_access", realmAccess));
        }

        return identity;
    }

    [Fact]
    public void Realm_roles_become_role_claims()
    {
        var identity = IdentityWith("""{"roles":["operator","offline_access"]}""");

        KeycloakRoleClaims.AddRealmRoles(identity);

        Assert.True(new ClaimsPrincipal(identity).IsInRole("operator"));
        Assert.True(new ClaimsPrincipal(identity).IsInRole("offline_access"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("""{"roles":[]}""")]
    [InlineData("""{"other":["operator"]}""")]
    [InlineData("""{"roles":"operator"}""")]
    [InlineData("""{"roles":[1,null,{"x":1}]}""")]
    [InlineData("not json")]
    public void Missing_or_malformed_claim_grants_no_roles(string? realmAccess)
    {
        var identity = IdentityWith(realmAccess);

        KeycloakRoleClaims.AddRealmRoles(identity);

        Assert.Empty(identity.FindAll("role"));
    }
}
