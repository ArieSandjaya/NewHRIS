using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Ohrm.Core.Api;
using Ohrm.Core.Authentication;
using Ohrm.Core.Authorization;
using Ohrm.Core.Pim;

namespace Ohrm.Api.Security;

/// <summary>The signed-in user of the current request, with the computed role set cached for the request.</summary>
public sealed class CurrentUser
{
    private readonly IHttpContextAccessor _http;
    private readonly RoleResolver _resolver;
    private IReadOnlyList<string>? _roles;

    public CurrentUser(IHttpContextAccessor http, RoleResolver resolver)
    {
        _http = http;
        _resolver = resolver;
    }

    /// <summary>The signed-in user with the computed roles, as needed by the employee data-level checks.</summary>
    public async Task<Actor> GetActorAsync(CancellationToken ct = default)
    {
        var user = User ?? throw new UnauthorizedApiException();
        return new Actor(user, await GetRoleNamesAsync(ct));
    }

    public AuthUser? User => SessionClaims.FromPrincipal(_http.HttpContext?.User);

    /// <summary>Base role + computed roles (ESS, ProjectAdmin, ...). Empty when nobody is signed in.</summary>
    public async Task<IReadOnlyList<string>> GetRoleNamesAsync(CancellationToken ct = default)
    {
        if (_roles != null)
        {
            return _roles;
        }
        var user = User;
        if (user == null)
        {
            return Array.Empty<string>();
        }
        _roles = await _resolver.ComputeRoleNamesAsync(user.UserRoleName, user.EmpNumber, ct);
        return _roles;
    }
}

/// <summary>
/// Global API gate, replacing ApiAuthorizationSubscriber. Order: public endpoints pass; everything else needs a session (401);
/// an endpoint without <see cref="LegacyApiAttribute"/> or <see cref="AuthenticatedOnlyAttribute"/> is denied (403);
/// otherwise the HTTP method must be allowed by the OR of the permissions of all the user's roles (403).
/// </summary>
public sealed class ApiAuthorizationFilter : IAsyncAuthorizationFilter
{
    private readonly CurrentUser _currentUser;
    private readonly PermissionService _permissions;

    public ApiAuthorizationFilter(CurrentUser currentUser, PermissionService permissions)
    {
        _currentUser = currentUser;
        _permissions = permissions;
    }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var metadata = context.ActionDescriptor.EndpointMetadata;
        if (metadata.OfType<PublicEndpointAttribute>().Any())
        {
            return;
        }

        if (_currentUser.User == null)
        {
            context.Result = Error(401, "Unauthorized");
            return;
        }

        if (metadata.OfType<AuthenticatedOnlyAttribute>().Any())
        {
            return;
        }

        var api = metadata.OfType<LegacyApiAttribute>().LastOrDefault();
        if (api == null)
        {
            context.Result = Error(403, "Unauthorized");
            return;
        }

        var ct = context.HttpContext.RequestAborted;
        var roles = await _currentUser.GetRoleNamesAsync(ct);
        var permission = await _permissions.GetApiPermissionsAsync(api.ApiName, roles, ct);
        if (!permission.Allows(context.HttpContext.Request.Method))
        {
            context.Result = Error(403, "Unauthorized");
        }
    }

    private static IActionResult Error(int status, string message)
    {
        return new ObjectResult(new ApiErrorEnvelope(status, message)) { StatusCode = status };
    }
}
