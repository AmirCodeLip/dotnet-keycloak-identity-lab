using System.Security.Claims;
using IdentityLab.Api.Security;
using Xunit;

namespace IdentityLab.Api.Tests;

public sealed class KeycloakRolesClaimsTransformationTests
{
    private readonly KeycloakRolesClaimsTransformation _sut = new();

    [Fact]
    public async Task TransformAsync_MapsRealmRolesToAspNetRoleClaims()
    {
        var identity = new ClaimsIdentity(
            [new Claim("realm_access", """{"roles":["user","admin"]}""")],
            authenticationType: "Bearer",
            nameType: "preferred_username",
            roleType: ClaimTypes.Role);
        var principal = new ClaimsPrincipal(identity);

        var result = await _sut.TransformAsync(principal);

        Assert.True(result.IsInRole("user"));
        Assert.True(result.IsInRole("admin"));
    }

    [Fact]
    public async Task TransformAsync_DoesNotAddRolesForUnauthenticatedPrincipal()
    {
        var identity = new ClaimsIdentity(
            [new Claim("realm_access", """{"roles":["admin"]}""")]);
        var principal = new ClaimsPrincipal(identity);

        var result = await _sut.TransformAsync(principal);

        Assert.False(result.IsInRole("admin"));
    }

    [Fact]
    public async Task TransformAsync_DoesNotDuplicateExistingRoleClaims()
    {
        var identity = new ClaimsIdentity(
            [
                new Claim("realm_access", """{"roles":["admin"]}"""),
                new Claim(ClaimTypes.Role, "admin")
            ],
            authenticationType: "Bearer",
            roleType: ClaimTypes.Role);
        var principal = new ClaimsPrincipal(identity);

        await _sut.TransformAsync(principal);

        Assert.Single(identity.FindAll(ClaimTypes.Role));
    }
}
