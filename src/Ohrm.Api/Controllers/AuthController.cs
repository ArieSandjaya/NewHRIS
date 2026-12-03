using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Ohrm.Api.Security;
using Ohrm.Core.Api;
using Ohrm.Core.Authentication;
using Ohrm.Core.Authorization;

namespace Ohrm.Api.Controllers;

[ApiController]
[Route("api/v2/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly LoginService _login;
    private readonly CurrentUser _currentUser;
    private readonly PermissionService _permissions;
    private readonly RoleResolver _roleResolver;

    public AuthController(LoginService login, CurrentUser currentUser, PermissionService permissions, RoleResolver roleResolver)
    {
        _login = login;
        _currentUser = currentUser;
        _permissions = permissions;
        _roleResolver = roleResolver;
    }

    public sealed record LoginRequest(string? Username, string? Password);

    public sealed record MeDto(int UserId, string UserRole, int? EmpNumber, IReadOnlyList<string> Roles);

    public sealed record ScreenPermissionDto(string Module, string Screen, bool CanRead, bool CanCreate, bool CanUpdate, bool CanDelete);

    [HttpPost("login")]
    [PublicEndpoint]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrEmpty(request.Username) || request.Username.Length > 40)
        {
            errors["username"] = new[] { "Required, at most 40 characters" };
        }
        if (string.IsNullOrEmpty(request.Password) || request.Password.Length > 255)
        {
            errors["password"] = new[] { "Required, at most 255 characters" };
        }
        if (errors.Count > 0)
        {
            throw new InvalidParamApiException(errors);
        }

        var result = await _login.LoginAsync(request.Username!, request.Password!, ct);
        if (!result.Succeeded)
        {
            throw new UnauthorizedApiException(MessageFor(result.Failure));
        }

        var user = result.User!;
        var principal = SessionClaims.ToPrincipal(user, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

        // The cookie is not yet part of this request's principal, so resolve the roles for the freshly authenticated user directly.
        var roles = await _roleResolver.ComputeRoleNamesAsync(user.UserRoleName, user.EmpNumber, ct);
        return Ok(ApiResponse.Ok(new MeDto(user.UserId, user.UserRoleName, user.EmpNumber, roles)));
    }

    [HttpPost("logout")]
    [AuthenticatedOnly]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }

    [HttpGet("me")]
    [AuthenticatedOnly]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var user = _currentUser.User!;
        var roles = await _currentUser.GetRoleNamesAsync(ct);
        return Ok(ApiResponse.Ok(new MeDto(user.UserId, user.UserRoleName, user.EmpNumber, roles)));
    }

    /// <summary>Permission of the signed-in user on a screen, for the SPA router. Unregistered screens are open (PHP rule).</summary>
    [HttpGet("screen-permissions")]
    [AuthenticatedOnly]
    public async Task<IActionResult> ScreenPermissions([FromQuery] string? module, [FromQuery] string? screen, CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrEmpty(module) || module.Length > 100)
        {
            errors["module"] = new[] { "Required, at most 100 characters" };
        }
        if (string.IsNullOrEmpty(screen) || screen.Length > 200)
        {
            errors["screen"] = new[] { "Required, at most 200 characters" };
        }
        if (errors.Count > 0)
        {
            throw new InvalidParamApiException(errors);
        }

        var roles = await _currentUser.GetRoleNamesAsync(ct);
        var permission = await _permissions.GetScreenPermissionsAsync(module!, screen!, roles, ct);
        return Ok(ApiResponse.Ok(new ScreenPermissionDto(
            module!, screen!, permission.CanRead, permission.CanCreate, permission.CanUpdate, permission.CanDelete)));
    }

    private static string MessageFor(LoginFailure? failure)
    {
        return failure switch
        {
            LoginFailure.UserDisabled => "Account disabled",
            LoginFailure.EmployeeNotAssigned => "Employee not assigned",
            LoginFailure.EmployeeTerminated => "Employee terminated",
            _ => "Invalid credentials",
        };
    }
}
