using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Ohrm.Api.Security;
using Ohrm.Core.Admin;
using Ohrm.Core.Api;

namespace Ohrm.Api.Controllers;

/// <summary>System users (UserAPI). Admin only, according to the seed permissions.</summary>
[ApiController]
[Route("api/v2/admin/users")]
public sealed class UsersController : ControllerBase
{
    private const string Api = @"OrangeHRM\Admin\Api\UserAPI";

    private readonly UserService _service;
    private readonly CurrentUser _currentUser;

    public UsersController(UserService service, CurrentUser currentUser)
    {
        _service = service;
        _currentUser = currentUser;
    }

    public sealed record UserRequest(string? Username, string? Password, bool? Status, int? UserRoleId, int? EmpNumber, bool? ChangePassword);

    private int ActingUserId => _currentUser.User!.UserId;

    [HttpGet]
    [LegacyApi(Api)]
    public async Task<IActionResult> List(
        [FromQuery] string? username,
        [FromQuery] string? userRoleId,
        [FromQuery] string? empNumber,
        [FromQuery] string? status,
        [FromQuery] string? limit,
        [FromQuery] string? offset,
        [FromQuery] string? sortField,
        [FromQuery] string? sortOrder,
        CancellationToken ct)
    {
        var errors = new FieldErrors();
        var roleId = ParseInt(userRoleId, "userRoleId", errors);
        var emp = ParseInt(empNumber, "empNumber", errors);
        var statusValue = ParseBool(status, "status", errors);
        errors.ThrowIfAny();

        var q = ListQuery.Parse(limit, offset, sortField, sortOrder, UserService.SortFields, "username");
        var page = await _service.ListAsync(new UserSearch(username, roleId, emp, statusValue), q, ct);
        return Ok(ApiResponse.List<UserView>(page.Items, page.Total));
    }

    /// <summary>Roles an admin may give to a user (<c>is_assignable</c>): Admin and ESS.</summary>
    [HttpGet("assignable-roles")]
    [LegacyApi(Api)]
    public async Task<IActionResult> AssignableRoles(CancellationToken ct)
    {
        var roles = await _service.GetAssignableRolesAsync(ct);
        return Ok(ApiResponse.List<UserRoleView>(roles, roles.Count));
    }

    [HttpGet("{id:int}")]
    [LegacyApi(Api)]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
    {
        return Ok(ApiResponse.Ok(await _service.GetAsync(id, ct)));
    }

    [HttpPost]
    [LegacyApi(Api)]
    public async Task<IActionResult> Create([FromBody] UserRequest request, CancellationToken ct)
    {
        var input = new UserInput(request.Username, request.Password, request.Status, request.UserRoleId, request.EmpNumber);
        return Ok(ApiResponse.Ok(await _service.CreateAsync(input, ActingUserId, ct)));
    }

    [HttpPut("{id:int}")]
    [LegacyApi(Api)]
    public async Task<IActionResult> Update(int id, [FromBody] UserRequest request, CancellationToken ct)
    {
        if (request.ChangePassword == null)
        {
            throw new InvalidParamApiException("changePassword", "Required");
        }
        var input = new UserInput(request.Username, request.Password, request.Status, request.UserRoleId, request.EmpNumber, request.ChangePassword.Value);
        return Ok(ApiResponse.Ok(await _service.UpdateAsync(id, input, ActingUserId, ct)));
    }

    [HttpDelete]
    [LegacyApi(Api)]
    public async Task<IActionResult> Delete([FromBody] IdsRequest request, CancellationToken ct)
    {
        var deleted = await _service.DeleteAsync(IdList.Require(request.Ids), ActingUserId, ct);
        return Ok(ApiResponse.Ok(deleted));
    }

    private static int? ParseInt(string? raw, string field, FieldErrors errors)
    {
        if (string.IsNullOrEmpty(raw))
        {
            return null;
        }
        if (int.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out var value))
        {
            return value;
        }
        errors.Add(field, "Should be a positive integer");
        return null;
    }

    private static bool? ParseBool(string? raw, string field, FieldErrors errors)
    {
        if (string.IsNullOrEmpty(raw))
        {
            return null;
        }
        if (raw == "true" || raw == "1")
        {
            return true;
        }
        if (raw == "false" || raw == "0")
        {
            return false;
        }
        errors.Add(field, "Should be true or false");
        return null;
    }
}

/// <summary>User-name availability check used by the user form (ValidationUserNameAPI): <c>valid</c> is true when the name is free.</summary>
[ApiController]
[Route("api/v2/admin/validation/user-name")]
public sealed class UserNameValidationController : ControllerBase
{
    private const string Api = @"OrangeHRM\Admin\Api\ValidationUserNameAPI";

    private readonly UserService _service;

    public UserNameValidationController(UserService service)
    {
        _service = service;
    }

    public sealed record AvailabilityDto(bool Valid);

    [HttpGet]
    [LegacyApi(Api)]
    public async Task<IActionResult> Check([FromQuery] string? userName, [FromQuery] int? userId, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(userName) || userName.Length > UserService.UsernameMax)
        {
            throw new InvalidParamApiException("userName", "Required, at most " + UserService.UsernameMax + " characters");
        }
        var free = await _service.IsUsernameAvailableAsync(userName, userId, ct);
        return Ok(ApiResponse.Ok(new AvailabilityDto(free)));
    }
}
