using System.Globalization;
using System.Security.Claims;
using Ohrm.Core.Authentication;

namespace Ohrm.Api.Security;

/// <summary>
/// Declares the legacy OrangeHRM API name (the PHP class, e.g. <c>OrangeHRM\Admin\Api\NationalityAPI</c>) that keys the endpoint in
/// <c>ohrm_api_permission</c>. Every endpoint needs exactly one of <see cref="LegacyApiAttribute"/>, <see cref="PublicEndpointAttribute"/>
/// or <see cref="AuthenticatedOnlyAttribute"/>; an endpoint with none is denied (the PHP "route without _api is forbidden" rule).
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false)]
public sealed class LegacyApiAttribute : Attribute
{
    public LegacyApiAttribute(string apiName)
    {
        ApiName = apiName;
    }

    public string ApiName { get; }
}

/// <summary>No authentication required (login, health). Use sparingly.</summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false)]
public sealed class PublicEndpointAttribute : Attribute
{
}

/// <summary>Any signed-in user may call it; no data-group permission is checked (e.g. "who am I", "my screen permissions").</summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false)]
public sealed class AuthenticatedOnlyAttribute : Attribute
{
}

/// <summary>Mapping between <see cref="AuthUser"/> and the claims stored in the session cookie.</summary>
public static class SessionClaims
{
    public const string RoleId = "ohrm:roleId";
    public const string RoleName = "ohrm:roleName";
    public const string EmpNumber = "ohrm:emp";
    public const string LastModified = "ohrm:lastModified";

    public static ClaimsPrincipal ToPrincipal(AuthUser user, string authenticationScheme)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString(CultureInfo.InvariantCulture)),
            new Claim(RoleId, user.UserRoleId.ToString(CultureInfo.InvariantCulture)),
            new Claim(RoleName, user.UserRoleName),
        };
        if (user.EmpNumber != null)
        {
            claims.Add(new Claim(EmpNumber, user.EmpNumber.Value.ToString(CultureInfo.InvariantCulture)));
        }
        if (user.LastModified != null)
        {
            claims.Add(new Claim(LastModified, user.LastModified));
        }
        return new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationScheme));
    }

    public static AuthUser? FromPrincipal(ClaimsPrincipal? principal)
    {
        if (principal?.Identity == null || !principal.Identity.IsAuthenticated)
        {
            return null;
        }
        var id = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var roleId = principal.FindFirst(RoleId)?.Value;
        var roleName = principal.FindFirst(RoleName)?.Value;
        if (!int.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out var userId)
            || !int.TryParse(roleId, NumberStyles.None, CultureInfo.InvariantCulture, out var userRoleId)
            || string.IsNullOrEmpty(roleName))
        {
            return null;
        }
        int? emp = null;
        if (int.TryParse(principal.FindFirst(EmpNumber)?.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var e))
        {
            emp = e;
        }
        return new AuthUser(userId, userRoleId, roleName, emp, principal.FindFirst(LastModified)?.Value);
    }
}
