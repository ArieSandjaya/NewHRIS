using Microsoft.EntityFrameworkCore;
using Ohrm.Core.Api;
using Ohrm.Core.Authentication;
using Ohrm.Core.Authorization;
using Ohrm.Domain;
using Ohrm.Domain.Entities;

namespace Ohrm.Core.Admin;

public sealed record UserRoleView(int Id, string Name, string DisplayName);

public sealed record EmployeeRef(int EmpNumber, string? EmployeeId, string FirstName, string? MiddleName, string LastName, int? TerminationId);

public sealed record UserView(int Id, string? UserName, bool Status, bool Deleted, UserRoleView UserRole, EmployeeRef? Employee);

public sealed record UserSearch(string? Username, int? UserRoleId, int? EmpNumber, bool? Status);

/// <summary>Body of create/update. <paramref name="Password"/> is only used on create or when <paramref name="ChangePassword"/> is true.</summary>
public sealed record UserInput(string? Username, string? Password, bool? Status, int? UserRoleId, int? EmpNumber, bool ChangePassword = true);

/// <summary>
/// System users (UserAPI / UserDao). Rules: username 5-40 characters and unique among users that are not deleted; password at most 64 characters
/// and strong enough (only on create, or on update with changePassword = true); the role must be assignable (Admin or ESS); status is required;
/// the employee must exist; deleting is SOFT and never the signed-in user.
/// <para>
/// Deliberate additions to the PHP behaviour: the last enabled Admin cannot be deleted (it would lock everyone out), and a user's session ends
/// when the user is modified (the login service compares <c>date_modified</c>), so role or password changes take effect immediately.
/// </para>
/// Not yet ported: restricting the employee to those "accessible" to the caller (arrives with PIM data scoping), social-media-only accounts.
/// </summary>
public sealed class UserService
{
    public const int UsernameMin = 5;
    public const int UsernameMax = 40;
    public const int PasswordMax = 64;

    public static readonly IReadOnlyCollection<string> SortFields = new[] { "username", "status", "role", "roleDisplayName", "firstName", "lastName" };

    private readonly OhrmDbContext _db;
    private readonly PasswordHasher _hasher;
    private readonly PasswordPolicy _policy;
    private readonly TimeProvider _clock;

    public UserService(OhrmDbContext db, PasswordHasher hasher, PasswordPolicy policy, TimeProvider? clock = null)
    {
        _db = db;
        _hasher = hasher;
        _policy = policy;
        _clock = clock ?? TimeProvider.System;
    }

    private static UserView ToView(User u)
    {
        var role = new UserRoleView(u.UserRole.Id, u.UserRole.Name, u.UserRole.DisplayName);
        EmployeeRef? employee = null;
        if (u.Employee != null)
        {
            var e = u.Employee;
            employee = new EmployeeRef(e.EmpNumber, e.EmployeeId, e.FirstName, e.MiddleName, e.LastName, e.TerminationId);
        }
        return new UserView(u.Id, u.UserName, u.Status, u.Deleted, role, employee);
    }

    public async Task<PagedResult<UserView>> ListAsync(UserSearch search, ListQuery q, CancellationToken ct = default)
    {
        IQueryable<User> query = _db.Users.AsNoTracking().Where(u => !u.Deleted && u.UserPassword != null);
        if (!string.IsNullOrEmpty(search.Username))
        {
            var username = search.Username;
            query = query.Where(u => u.UserName == username);
        }
        if (search.UserRoleId != null)
        {
            var roleId = search.UserRoleId.Value;
            query = query.Where(u => u.UserRoleId == roleId);
        }
        if (search.EmpNumber != null)
        {
            var emp = search.EmpNumber.Value;
            query = query.Where(u => u.EmpNumber == emp);
        }
        if (search.Status != null)
        {
            var status = search.Status.Value;
            query = query.Where(u => u.Status == status);
        }

        var total = await query.CountAsync(ct);

        switch (q.SortField)
        {
            case "status":
                query = q.Descending ? query.OrderByDescending(u => u.Status) : query.OrderBy(u => u.Status);
                break;
            case "role":
                query = q.Descending ? query.OrderByDescending(u => u.UserRole.Name) : query.OrderBy(u => u.UserRole.Name);
                break;
            case "roleDisplayName":
                query = q.Descending ? query.OrderByDescending(u => u.UserRole.DisplayName) : query.OrderBy(u => u.UserRole.DisplayName);
                break;
            case "firstName":
                query = q.Descending ? query.OrderByDescending(u => u.Employee!.FirstName) : query.OrderBy(u => u.Employee!.FirstName);
                break;
            case "lastName":
                query = q.Descending ? query.OrderByDescending(u => u.Employee!.LastName) : query.OrderBy(u => u.Employee!.LastName);
                break;
            default:
                query = q.Descending ? query.OrderByDescending(u => u.UserName) : query.OrderBy(u => u.UserName);
                break;
        }
        query = query.Skip(q.Offset);
        if (!q.Unlimited)
        {
            query = query.Take(q.Limit);
        }

        var rows = await query.Include(u => u.UserRole).Include(u => u.Employee).ToListAsync(ct);
        return new PagedResult<UserView>(rows.Select(ToView).ToList(), total);
    }

    public async Task<UserView> GetAsync(int id, CancellationToken ct = default)
    {
        var user = await _db.Users.AsNoTracking()
            .Include(u => u.UserRole)
            .Include(u => u.Employee)
            .FirstOrDefaultAsync(u => u.Id == id && !u.Deleted, ct);
        if (user == null)
        {
            throw new NotFoundApiException();
        }
        return ToView(user);
    }

    public async Task<IReadOnlyList<UserRoleView>> GetAssignableRolesAsync(CancellationToken ct = default)
    {
        var roles = await _db.UserRoles.AsNoTracking().Where(r => r.IsAssignable == true).OrderBy(r => r.Name).ToListAsync(ct);
        return roles.Select(r => new UserRoleView(r.Id, r.Name, r.DisplayName)).ToList();
    }

    /// <summary>True when the user name is free (ValidationUserNameAPI). <paramref name="ignoreUserId"/> skips the user being edited.</summary>
    public async Task<bool> IsUsernameAvailableAsync(string username, int? ignoreUserId, CancellationToken ct = default)
    {
        var taken = await _db.Users.AnyAsync(u => u.UserName == username && !u.Deleted && (ignoreUserId == null || u.Id != ignoreUserId), ct);
        return !taken;
    }

    public async Task<UserView> CreateAsync(UserInput input, int actingUserId, CancellationToken ct = default)
    {
        await ValidateAsync(input, null, passwordRequired: true, ct);
        var user = new User
        {
            UserName = input.Username,
            UserPassword = _hasher.Hash(input.Password!),
            Status = input.Status!.Value,
            Deleted = false,
            UserRoleId = input.UserRoleId!.Value,
            EmpNumber = input.EmpNumber!.Value,
            DateEntered = _clock.GetUtcNow().UtcDateTime,
            CreatedBy = actingUserId,
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);
        return await GetAsync(user.Id, ct);
    }

    public async Task<UserView> UpdateAsync(int id, UserInput input, int actingUserId, CancellationToken ct = default)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id && !u.Deleted, ct);
        if (user == null)
        {
            throw new NotFoundApiException();
        }
        await ValidateAsync(input, id, passwordRequired: input.ChangePassword, ct);

        user.UserName = input.Username;
        user.Status = input.Status!.Value;
        user.UserRoleId = input.UserRoleId!.Value;
        user.EmpNumber = input.EmpNumber!.Value;
        if (input.ChangePassword)
        {
            user.UserPassword = _hasher.Hash(input.Password!);
        }
        user.DateModified = _clock.GetUtcNow().UtcDateTime;
        user.ModifiedUserId = actingUserId;
        await _db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    /// <summary>Soft-deletes the given users; returns the ids actually deleted.</summary>
    public async Task<IReadOnlyList<int>> DeleteAsync(IReadOnlyList<int> ids, int actingUserId, CancellationToken ct = default)
    {
        if (ids.Contains(actingUserId))
        {
            throw new InvalidParamApiException("ids", "The signed-in user cannot be deleted");
        }

        var idList = ids.ToList();
        var rows = await _db.Users.Where(u => idList.Contains(u.Id) && !u.Deleted).ToListAsync(ct);
        if (rows.Count == 0)
        {
            throw new NotFoundApiException();
        }

        var deletedIds = rows.Select(r => r.Id).ToList();
        var remainingAdmins = await _db.Users.CountAsync(
            u => !u.Deleted && u.Status && u.UserRole.Name == RoleNames.Admin && !deletedIds.Contains(u.Id), ct);
        if (remainingAdmins == 0)
        {
            throw new InvalidParamApiException("ids", "The last enabled Admin cannot be deleted");
        }

        foreach (var row in rows)
        {
            row.Deleted = true;
        }
        await _db.SaveChangesAsync(ct);
        return deletedIds;
    }

    private async Task ValidateAsync(UserInput input, int? ignoreId, bool passwordRequired, CancellationToken ct)
    {
        var errors = new FieldErrors();

        if (string.IsNullOrEmpty(input.Username))
        {
            errors.Add("username", "Required");
        }
        else if (input.Username.Length < UsernameMin || input.Username.Length > UsernameMax)
        {
            errors.Add("username", $"Should be between {UsernameMin} and {UsernameMax} characters");
        }

        if (passwordRequired)
        {
            if (string.IsNullOrEmpty(input.Password))
            {
                errors.Add("password", "Required");
            }
            else
            {
                if (input.Password.Length > PasswordMax)
                {
                    errors.Add("password", $"Should not exceed {PasswordMax} characters");
                }
                foreach (var message in _policy.Validate(input.Password))
                {
                    errors.Add("password", message);
                }
            }
        }

        if (input.Status == null)
        {
            errors.Add("status", "Required");
        }
        if (input.UserRoleId == null)
        {
            errors.Add("userRoleId", "Required");
        }
        if (input.EmpNumber == null)
        {
            errors.Add("empNumber", "Required");
        }
        errors.ThrowIfAny();

        var username = input.Username!;
        if (!await IsUsernameAvailableAsync(username, ignoreId, ct))
        {
            errors.Add("username", "Already exists");
        }
        var roleId = input.UserRoleId!.Value;
        if (!await _db.UserRoles.AnyAsync(r => r.Id == roleId && r.IsAssignable == true, ct))
        {
            errors.Add("userRoleId", "Invalid or not assignable");
        }
        var emp = input.EmpNumber!.Value;
        if (!await _db.Employees.AnyAsync(e => e.EmpNumber == emp, ct))
        {
            errors.Add("empNumber", "Employee not found");
        }
        errors.ThrowIfAny();
    }
}
