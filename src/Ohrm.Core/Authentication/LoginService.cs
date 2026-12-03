using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Ohrm.Domain;
using Ohrm.Domain.Entities;

namespace Ohrm.Core.Authentication;

public enum LoginFailure
{
    /// <summary>Unknown user, deleted user, no password, or wrong password (deliberately indistinguishable).</summary>
    InvalidCredentials,

    /// <summary>Correct password, but the account is disabled (AuthenticationException::userDisabled).</summary>
    UserDisabled,

    /// <summary>Correct password, but the user has no employee (AuthenticationException::employeeNotAssigned).</summary>
    EmployeeNotAssigned,

    /// <summary>Correct password, but the employee has a termination record (AuthenticationException::employeeTerminated).</summary>
    EmployeeTerminated,
}

/// <summary>What the session keeps about the signed-in user (AuthUser attributes in the PHP app).</summary>
public sealed record AuthUser(int UserId, int UserRoleId, string UserRoleName, int? EmpNumber, string? LastModified);

public sealed record LoginResult(AuthUser? User, LoginFailure? Failure)
{
    public bool Succeeded => User != null;

    public static LoginResult Success(AuthUser user) => new LoginResult(user, null);

    public static LoginResult Fail(LoginFailure failure) => new LoginResult(null, failure);
}

/// <summary>
/// Local username/password login, following AuthenticationService + UserService::getCredentials + LoginService::addLogin.
/// Order of checks is the PHP order: credentials first, then enabled, employee assigned, employee not terminated.
/// </summary>
public sealed class LoginService
{
    // Verified against when the user does not exist, so unknown users cost the same time as known ones.
    private static readonly string TimingEqualizerHash = new PasswordHasher().Hash("timing-equalizer");

    private readonly OhrmDbContext _db;
    private readonly PasswordHasher _hasher;
    private readonly TimeProvider _clock;

    public LoginService(OhrmDbContext db, PasswordHasher hasher, TimeProvider? clock = null)
    {
        _db = db;
        _hasher = hasher;
        _clock = clock ?? TimeProvider.System;
    }

    public async Task<LoginResult> LoginAsync(string username, string password, CancellationToken ct = default)
    {
        var user = await _db.Users
            .Include(u => u.UserRole)
            .Include(u => u.Employee)
            .FirstOrDefaultAsync(u => u.UserName == username && u.UserPassword != null && !u.Deleted, ct);

        if (user == null)
        {
            _hasher.Verify(password, TimingEqualizerHash);
            return LoginResult.Fail(LoginFailure.InvalidCredentials);
        }

        var stored = user.UserPassword!;
        var verified = false;
        var needsUpgrade = false;
        if (_hasher.IsBcrypt(stored))
        {
            verified = _hasher.Verify(password, stored);
        }
        else if (_hasher.IsLegacyMd5(stored))
        {
            verified = _hasher.VerifyLegacyMd5(password, stored);
            needsUpgrade = verified;
        }
        else
        {
            _hasher.Verify(password, TimingEqualizerHash);
        }

        if (!verified)
        {
            return LoginResult.Fail(LoginFailure.InvalidCredentials);
        }

        var now = _clock.GetUtcNow().UtcDateTime;
        if (needsUpgrade)
        {
            // 3.x MD5 -> bcrypt, as UserService::getCredentials does on first successful login.
            user.UserPassword = _hasher.Hash(password);
            user.DateModified = now;
            await _db.SaveChangesAsync(ct);
        }

        if (!user.Status)
        {
            return LoginResult.Fail(LoginFailure.UserDisabled);
        }
        if (user.EmpNumber == null)
        {
            return LoginResult.Fail(LoginFailure.EmployeeNotAssigned);
        }
        if (user.Employee != null && user.Employee.TerminationId != null)
        {
            return LoginResult.Fail(LoginFailure.EmployeeTerminated);
        }

        _db.LoginLogs.Add(new LoginLog
        {
            UserId = user.Id,
            UserName = user.UserName,
            UserRoleName = user.UserRole.Name,
            UserRolePredefined = user.UserRole.IsPredefined == true ? 1 : 0,
            LoginTime = now,
        });
        await _db.SaveChangesAsync(ct);

        var lastModified = user.DateModified ?? user.DateEntered;
        return LoginResult.Success(new AuthUser(
            user.Id,
            user.UserRoleId,
            user.UserRole.Name,
            user.EmpNumber,
            lastModified?.ToString("o", CultureInfo.InvariantCulture)));
    }

    /// <summary>
    /// Session re-validation (replaces the PHP "user_last_modified" check): the session stays valid only while the user still exists,
    /// is not deleted, is enabled, and has not been modified since sign-in (e.g. role or password change).
    /// </summary>
    public async Task<bool> IsSessionStillValidAsync(AuthUser sessionUser, CancellationToken ct = default)
    {
        var current = await _db.Users
            .AsNoTracking()
            .Where(u => u.Id == sessionUser.UserId)
            .Select(u => new { u.Deleted, u.Status, u.DateModified, u.DateEntered, u.UserRoleId })
            .FirstOrDefaultAsync(ct);
        if (current == null || current.Deleted || !current.Status)
        {
            return false;
        }
        var last = (current.DateModified ?? current.DateEntered)?.ToString("o", CultureInfo.InvariantCulture);
        return last == sessionUser.LastModified && current.UserRoleId == sessionUser.UserRoleId;
    }
}
