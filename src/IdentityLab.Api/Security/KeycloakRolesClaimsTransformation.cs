using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;

namespace IdentityLab.Api.Security;

/// <summary>
/// Keycloak places realm roles in realm_access.roles. Convert those values
/// into standard role claims so [Authorize(Roles = "...")] works naturally.
/// </summary>
public sealed class KeycloakRolesClaimsTransformation : IClaimsTransformation
{
    public Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (principal.Identity is not ClaimsIdentity identity || !identity.IsAuthenticated)
            return Task.FromResult(principal);

        const string realmAccessClaim = "realm_access";
        var realmAccess = principal.FindFirst(realmAccessClaim)?.Value;
        if (string.IsNullOrWhiteSpace(realmAccess))
            return Task.FromResult(principal);

        try
        {
            using var document = System.Text.Json.JsonDocument.Parse(realmAccess);
            if (!document.RootElement.TryGetProperty("roles", out var roles) ||
                roles.ValueKind != System.Text.Json.JsonValueKind.Array)
                return Task.FromResult(principal);

            foreach (var role in roles.EnumerateArray())
            {
                if (role.ValueKind != System.Text.Json.JsonValueKind.String)
                    continue;

                var roleName = role.GetString();
                if (!string.IsNullOrWhiteSpace(roleName) &&
                    !identity.HasClaim(identity.RoleClaimType, roleName))
                {
                    identity.AddClaim(new Claim(identity.RoleClaimType, roleName));
                }
            }
        }
        catch (System.Text.Json.JsonException)
        {
            // Ignore malformed optional role data; endpoint authorization remains denied.
        }

        return Task.FromResult(principal);
    }
}
