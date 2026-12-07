using Microsoft.EntityFrameworkCore;
using Ohrm.Core.Api;
using Ohrm.Core.Authentication;
using Ohrm.Core.Authorization;
using Ohrm.Domain;
using Ohrm.Domain.Entities;

namespace Ohrm.Core.Setup;

public sealed record SetupRequest(
    string OrganizationName,
    string CountryCode,
    string AdminFirstName,
    string AdminLastName,
    string AdminUserName,
    string AdminPassword,
    string? AdminEmail = null,
    string? AdminContact = null,
    string LanguageCode = "en_US");

/// <summary>
/// Creates the per-instance data of a fresh installation, in the order of the PHP installer (AppSetupUtility):
/// organization info, root subunit name, default language, admin employee (employee id 0001), admin user (role Admin),
/// employee id counter. Run once, against a database that already has db/schema.sql and the db/seed/*.sql files loaded.
/// <para>The PHP installer also writes an "instance identifier" for telemetry; that is deliberately not reproduced.</para>
/// </summary>
public sealed class SetupService
{
    public const string DefaultLanguageConfigKey = "admin.localization.default_language";
    public const string FirstEmployeeId = "0001";

    private readonly OhrmDbContext _db;
    private readonly PasswordHasher _hasher;
    private readonly PasswordPolicy _policy;
    private readonly TimeProvider _clock;

    public SetupService(OhrmDbContext db, PasswordHasher hasher, PasswordPolicy? policy = null, TimeProvider? clock = null)
    {
        _db = db;
        _hasher = hasher;
        _policy = policy ?? new PasswordPolicy();
        _clock = clock ?? TimeProvider.System;
    }

    /// <summary>An instance is installed as soon as any user exists.</summary>
    public Task<bool> IsInstalledAsync(CancellationToken ct = default)
    {
        return _db.Users.AnyAsync(ct);
    }

    public async Task InstallAsync(SetupRequest request, CancellationToken ct = default)
    {
        if (await IsInstalledAsync(ct))
        {
            throw new BadRequestApiException("The instance is already installed");
        }
        await ValidateAsync(request, ct);

        var now = _clock.GetUtcNow().UtcDateTime;
        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        // 1. organization info
        _db.Organizations.Add(new Ohrm.Domain.Entities.Organization { Name = request.OrganizationName, Country = request.CountryCode });

        // 2. the root of the organization tree (nested set, level 0) carries the organization name
        var root = await _db.Subunits.FirstAsync(s => s.Level == (ushort)0, ct);
        root.Name = request.OrganizationName;

        // 3. default language
        await SetConfigAsync(DefaultLanguageConfigKey, request.LanguageCode, ct);

        // 4. admin employee
        var employee = new Employee
        {
            EmployeeId = FirstEmployeeId,
            FirstName = request.AdminFirstName,
            LastName = request.AdminLastName,
            MiddleName = string.Empty,
            WorkEmail = request.AdminEmail,
            WorkTelephone = request.AdminContact,
        };
        _db.Employees.Add(employee);
        await _db.SaveChangesAsync(ct);

        // 5. admin user
        var adminRole = await _db.UserRoles.FirstAsync(r => r.Name == RoleNames.Admin, ct);
        _db.Users.Add(new User
        {
            UserRoleId = adminRole.Id,
            EmpNumber = employee.EmpNumber,
            UserName = request.AdminUserName,
            UserPassword = _hasher.Hash(request.AdminPassword),
            DateEntered = now,
            Status = true,
            Deleted = false,
        });

        // 6. employee id counter
        var counter = await _db.UniqueIds.FirstAsync(u => u.TableName == "hs_hr_employee", ct);
        counter.LastId = 1;

        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    private async Task ValidateAsync(SetupRequest r, CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(r.OrganizationName) || r.OrganizationName.Length > 100)
        {
            errors["organizationName"] = new[] { "Required, at most 100 characters" };
        }
        if (string.IsNullOrWhiteSpace(r.AdminFirstName) || r.AdminFirstName.Length > 30)
        {
            errors["adminFirstName"] = new[] { "Required, at most 30 characters" };
        }
        if (string.IsNullOrWhiteSpace(r.AdminLastName) || r.AdminLastName.Length > 30)
        {
            errors["adminLastName"] = new[] { "Required, at most 30 characters" };
        }
        if (r.AdminUserName is null || r.AdminUserName.Length < 5 || r.AdminUserName.Length > 40)
        {
            errors["adminUserName"] = new[] { "Should be between 5 and 40 characters" };
        }
        var passwordErrors = _policy.Validate(r.AdminPassword ?? string.Empty);
        if (passwordErrors.Count > 0)
        {
            errors["adminPassword"] = passwordErrors.ToArray();
        }
        if (!await _db.Countries.AnyAsync(c => c.CountryCode == r.CountryCode, ct))
        {
            errors["countryCode"] = new[] { "Unknown country code" };
        }
        if (errors.Count > 0)
        {
            throw new InvalidParamApiException(errors);
        }
    }

    private async Task SetConfigAsync(string name, string value, CancellationToken ct)
    {
        var existing = await _db.Configs.FirstOrDefaultAsync(c => c.Name == name, ct);
        if (existing == null)
        {
            _db.Configs.Add(new Config { Name = name, Value = value });
        }
        else
        {
            existing.Value = value;
        }
    }
}
