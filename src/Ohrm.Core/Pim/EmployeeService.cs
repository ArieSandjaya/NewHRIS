using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Ohrm.Core.Api;
using Ohrm.Domain;
using Ohrm.Domain.Entities;

namespace Ohrm.Core.Pim;

public sealed record IdName(int Id, string Name);

public sealed record SupervisorRef(int EmpNumber, string FirstName, string? MiddleName, string LastName);

public sealed record EmployeeListItem(
    int EmpNumber, string? EmployeeId, string FirstName, string? MiddleName, string LastName, int? TerminationId,
    IdName? JobTitle, IdName? Subunit, IdName? EmploymentStatus, IReadOnlyList<SupervisorRef> Supervisors);

public sealed record EmployeeCreateInput(string? FirstName, string? MiddleName, string? LastName, string? EmployeeId);

public sealed record EmployeeListFilter(
    string? NameOrId, string? EmployeeId, int? EmploymentStatusId, int? JobTitleId, int? SubunitId, int? SupervisorEmpNumber, string? IncludeEmployees);

public sealed record PersonalDetailsInput(
    string? FirstName, string? MiddleName, string? LastName, string? EmployeeId, string? OtherId, string? DrivingLicenseNo,
    string? DrivingLicenseExpiredDate, int? Gender, string? MaritalStatus, int? NationalityId, string? Birthday);

public sealed record PersonalDetailsView(
    int EmpNumber, string? EmployeeId, string FirstName, string? MiddleName, string LastName, string? OtherId, string? DrivingLicenseNo,
    string? DrivingLicenseExpiredDate, int? Gender, string? MaritalStatus, IdName? Nationality, string? Birthday);

public sealed record JobDetailsInput(int? JobTitleId, int? JobCategoryId, int? SubunitId, int? EmploymentStatusId, string? JoinedDate);

public sealed record JobDetailsView(
    int EmpNumber, string? JoinedDate, IdName? JobTitle, IdName? JobCategory, IdName? Subunit, IdName? EmploymentStatus, int? TerminationId);

/// <summary>Pure rules for PIM input, kept separate so they can be tested without a database.</summary>
public static class EmployeeRules
{
    public const int NameMax = 30;
    public const int EmployeeIdMax = 10;
    public const int OtherIdMax = 30;
    public const int LicenseMax = 100;
    public static readonly string[] MaritalStatuses = { "Single", "Married", "Other" };
    public static readonly string[] IncludeModes = { "onlyCurrent", "currentAndPast", "onlyPast" };

    public static bool TryParseDate(string? text, out DateTime date)
    {
        return DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }

    /// <summary>Next automatic employee id: highest all-digit id + 1, zero-padded to 4 digits; "0001" when there is none.</summary>
    public static string NextEmployeeId(IEnumerable<string?> existing)
    {
        long max = 0;
        foreach (var id in existing)
        {
            if (!string.IsNullOrEmpty(id) && id.Length <= EmployeeIdMax && id.All(char.IsAsciiDigit) && long.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out var n) && n > max)
            {
                max = n;
            }
        }
        return (max + 1).ToString("D4", CultureInfo.InvariantCulture);
    }

    /// <summary>Splits a search text into words (names are matched word by word, so "john smi" finds John Smith).</summary>
    public static string[] SearchWords(string? text)
    {
        return (text ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}

// ------------------------------------------------------------------------------------------------------------------------
// Employees. The list is filtered by the actor's scope (EmployeeAccessService): Admin = everyone, Supervisor = self + the whole
// subordinate chain, ESS = self. Purged employees are never shown. includeEmployees: onlyCurrent (default), currentAndPast, onlyPast.
// Names: first and last required, <= 30 characters; middle optional. employeeId <= 10, unique, generated when empty.
// ------------------------------------------------------------------------------------------------------------------------
public sealed class EmployeeService
{
    public static readonly IReadOnlyCollection<string> SortFields = new[] { "employeeId", "firstName", "lastName", "jobTitle", "employmentStatus", "subunit" };

    private readonly OhrmDbContext _db;
    private readonly EmployeeAccessService _access;

    public EmployeeService(OhrmDbContext db, EmployeeAccessService access)
    {
        _db = db;
        _access = access;
    }

    private static IdName? Ref(int? id, string? name) => id == null ? null : new IdName(id.Value, name ?? string.Empty);

    public async Task<PagedResult<EmployeeListItem>> ListAsync(Actor actor, ListQuery q, EmployeeListFilter f, CancellationToken ct = default)
    {
        var errors = new FieldErrors();
        if (f.IncludeEmployees != null && !EmployeeRules.IncludeModes.Contains(f.IncludeEmployees))
        {
            errors.Add("includeEmployees", "Should be one of: " + string.Join(", ", EmployeeRules.IncludeModes));
        }
        errors.ThrowIfAny();

        var scope = await _access.GetScopeAsync(actor, PimDataGroups.Employee, ct);
        IQueryable<Employee> query = _db.Employees.AsNoTracking().Where(e => e.PurgedAt == null);
        if (!scope.All)
        {
            var allowed = scope.EmpNumbers.ToList();
            query = query.Where(e => allowed.Contains(e.EmpNumber));
        }

        switch (f.IncludeEmployees ?? "onlyCurrent")
        {
            case "onlyPast":
                query = query.Where(e => e.TerminationId != null);
                break;
            case "currentAndPast":
                break;
            default:
                query = query.Where(e => e.TerminationId == null);
                break;
        }

        foreach (var word in EmployeeRules.SearchWords(f.NameOrId))
        {
            var w = word;
            query = query.Where(e => e.FirstName.Contains(w) || e.MiddleName.Contains(w) || e.LastName.Contains(w) || (e.EmployeeId != null && e.EmployeeId == w));
        }
        if (!string.IsNullOrWhiteSpace(f.EmployeeId))
        {
            var id = f.EmployeeId.Trim();
            query = query.Where(e => e.EmployeeId == id);
        }
        if (f.EmploymentStatusId != null)
        {
            query = query.Where(e => e.EmpStatus == f.EmploymentStatusId);
        }
        if (f.JobTitleId != null)
        {
            query = query.Where(e => e.JobTitleCode == f.JobTitleId);
        }
        if (f.SubunitId != null)
        {
            var root = await _db.Subunits.AsNoTracking().FirstOrDefaultAsync(s => s.Id == f.SubunitId, ct);
            if (root == null || root.Lft == null || root.Rgt == null)
            {
                return new PagedResult<EmployeeListItem>(Array.Empty<EmployeeListItem>(), 0);
            }
            var lft = root.Lft;
            var rgt = root.Rgt;
            var subunitIds = _db.Subunits.Where(s => s.Lft >= lft && s.Rgt <= rgt).Select(s => s.Id);
            query = query.Where(e => e.WorkStation != null && subunitIds.Contains(e.WorkStation.Value));
        }
        if (f.SupervisorEmpNumber != null)
        {
            var sup = f.SupervisorEmpNumber;
            var subs = _db.ReportTos.Where(r => r.ErepSupEmpNumber == sup).Select(r => r.ErepSubEmpNumber);
            query = query.Where(e => subs.Contains(e.EmpNumber));
        }

        var total = await query.CountAsync(ct);

        IOrderedQueryable<Employee> ordered = q.SortField switch
        {
            "employeeId" => q.Descending ? query.OrderByDescending(e => e.EmployeeId) : query.OrderBy(e => e.EmployeeId),
            "lastName" => q.Descending ? query.OrderByDescending(e => e.LastName) : query.OrderBy(e => e.LastName),
            "jobTitle" => q.Descending ? query.OrderByDescending(e => e.JobTitle!.JobTitleName) : query.OrderBy(e => e.JobTitle!.JobTitleName),
            "employmentStatus" => q.Descending ? query.OrderByDescending(e => e.EmpStatusNav!.Name) : query.OrderBy(e => e.EmpStatusNav!.Name),
            "subunit" => q.Descending ? query.OrderByDescending(e => e.SubDivision!.Name) : query.OrderBy(e => e.SubDivision!.Name),
            _ => q.Descending ? query.OrderByDescending(e => e.FirstName) : query.OrderBy(e => e.FirstName),
        };
        var paged = ordered.ThenBy(e => e.EmpNumber).Skip(q.Offset);
        if (!q.Unlimited)
        {
            paged = paged.Take(q.Limit);
        }
        var rows = await paged.Include(e => e.JobTitle).Include(e => e.SubDivision).Include(e => e.EmpStatusNav).ToListAsync(ct);

        var ids = rows.Select(r => r.EmpNumber).ToList();
        var links = await _db.ReportTos.AsNoTracking().Include(r => r.Supervisor).Where(r => ids.Contains(r.ErepSubEmpNumber)).ToListAsync(ct);
        var supervisorsByEmployee = links.GroupBy(l => l.ErepSubEmpNumber).ToDictionary(
            g => g.Key,
            g => (IReadOnlyList<SupervisorRef>)g.Select(l => new SupervisorRef(l.Supervisor.EmpNumber, l.Supervisor.FirstName, l.Supervisor.MiddleName, l.Supervisor.LastName)).ToList());

        var items = rows.Select(e => new EmployeeListItem(
            e.EmpNumber, e.EmployeeId, e.FirstName, e.MiddleName, e.LastName, e.TerminationId,
            Ref(e.JobTitleCode, e.JobTitle?.JobTitleName), Ref(e.WorkStation, e.SubDivision?.Name), Ref(e.EmpStatus, e.EmpStatusNav?.Name),
            supervisorsByEmployee.GetValueOrDefault(e.EmpNumber) ?? Array.Empty<SupervisorRef>())).ToList();
        return new PagedResult<EmployeeListItem>(items, total);
    }

    public async Task<EmployeeListItem> GetAsync(Actor actor, int empNumber, CancellationToken ct = default)
    {
        await _access.RequireAsync(actor, PimDataGroups.Employee, empNumber, Operation.Read, ct);
        var e = await _db.Employees.AsNoTracking().Include(x => x.JobTitle).Include(x => x.SubDivision).Include(x => x.EmpStatusNav)
            .FirstOrDefaultAsync(x => x.EmpNumber == empNumber && x.PurgedAt == null, ct);
        if (e == null)
        {
            throw new NotFoundApiException();
        }
        var supervisors = await _db.ReportTos.AsNoTracking().Include(r => r.Supervisor).Where(r => r.ErepSubEmpNumber == empNumber)
            .Select(r => new SupervisorRef(r.Supervisor.EmpNumber, r.Supervisor.FirstName, r.Supervisor.MiddleName, r.Supervisor.LastName)).ToListAsync(ct);
        return new EmployeeListItem(
            e.EmpNumber, e.EmployeeId, e.FirstName, e.MiddleName, e.LastName, e.TerminationId,
            Ref(e.JobTitleCode, e.JobTitle?.JobTitleName), Ref(e.WorkStation, e.SubDivision?.Name), Ref(e.EmpStatus, e.EmpStatusNav?.Name), supervisors);
    }

    public async Task<EmployeeListItem> CreateAsync(EmployeeCreateInput input, CancellationToken ct = default)
    {
        var errors = new FieldErrors();
        errors.RequireString("firstName", input.FirstName, EmployeeRules.NameMax);
        errors.RequireString("lastName", input.LastName, EmployeeRules.NameMax);
        errors.OptionalString("middleName", input.MiddleName, EmployeeRules.NameMax);
        errors.OptionalString("employeeId", input.EmployeeId, EmployeeRules.EmployeeIdMax);
        errors.ThrowIfAny();

        string employeeId;
        if (string.IsNullOrWhiteSpace(input.EmployeeId))
        {
            var existing = await _db.Employees.AsNoTracking().Where(e => e.EmployeeId != null).Select(e => e.EmployeeId).ToListAsync(ct);
            employeeId = EmployeeRules.NextEmployeeId(existing);
        }
        else
        {
            employeeId = input.EmployeeId.Trim();
            await EnsureEmployeeIdFreeAsync(employeeId, null, errors, ct);
        }

        var entity = new Employee
        {
            FirstName = input.FirstName!.Trim(),
            MiddleName = input.MiddleName?.Trim() ?? string.Empty,
            LastName = input.LastName!.Trim(),
            EmployeeId = employeeId,
        };
        _db.Employees.Add(entity);
        await _db.SaveChangesAsync(ct);
        return new EmployeeListItem(entity.EmpNumber, entity.EmployeeId, entity.FirstName, entity.MiddleName, entity.LastName, null, null, null, null, Array.Empty<SupervisorRef>());
    }

    /// <summary>Hard-deletes the given employees (EmployeeAPI DELETE). Ids outside the actor's scope are refused; the actor cannot delete themselves.</summary>
    public async Task<IReadOnlyList<int>> DeleteAsync(Actor actor, IReadOnlyList<int> empNumbers, CancellationToken ct = default)
    {
        var ids = empNumbers.ToList();
        if (actor.OwnEmpNumber != null && ids.Contains(actor.OwnEmpNumber.Value))
        {
            throw new BadRequestApiException("Cannot delete your own employee record");
        }
        var scope = await _access.GetScopeAsync(actor, PimDataGroups.Employee, ct);
        if (ids.Any(i => !scope.Contains(i)))
        {
            throw new ForbiddenApiException();
        }
        var rows = await _db.Employees.Where(e => ids.Contains(e.EmpNumber) && e.PurgedAt == null).ToListAsync(ct);
        if (rows.Count == 0)
        {
            throw new NotFoundApiException();
        }
        var links = await _db.ReportTos.Where(r => ids.Contains(r.ErepSupEmpNumber) || ids.Contains(r.ErepSubEmpNumber)).ToListAsync(ct);
        var terminations = await _db.EmployeeTerminationRecords.Where(t => t.EmpNumber != null && ids.Contains(t.EmpNumber.Value)).ToListAsync(ct);
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            foreach (var row in rows)
            {
                row.TerminationId = null;
            }
            await _db.SaveChangesAsync(ct);
            _db.ReportTos.RemoveRange(links);
            _db.EmployeeTerminationRecords.RemoveRange(terminations);
            _db.Employees.RemoveRange(rows);
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new BadRequestApiException("Cannot delete: the employee is in use");
        }
        return rows.Select(r => r.EmpNumber).ToList();
    }

    // ---- personal details ----------------------------------------------------------------------------------------------

    public async Task<PersonalDetailsView> GetPersonalDetailsAsync(Actor actor, int empNumber, CancellationToken ct = default)
    {
        await _access.RequireAsync(actor, PimDataGroups.PersonalDetail, empNumber, Operation.Read, ct);
        var e = await _db.Employees.AsNoTracking().Include(x => x.Nationality).FirstOrDefaultAsync(x => x.EmpNumber == empNumber && x.PurgedAt == null, ct);
        if (e == null)
        {
            throw new NotFoundApiException();
        }
        return new PersonalDetailsView(
            e.EmpNumber, e.EmployeeId, e.FirstName, e.MiddleName, e.LastName, e.OtherId, e.DrivingLicenseNo, FormatDate(e.DrivingLicenseExpiredDate),
            e.Gender, e.MaritalStatus, Ref(e.NationCode, e.Nationality?.Name), FormatDate(e.Birthday));
    }

    public async Task<PersonalDetailsView> UpdatePersonalDetailsAsync(Actor actor, int empNumber, PersonalDetailsInput i, CancellationToken ct = default)
    {
        await _access.RequireAsync(actor, PimDataGroups.PersonalDetail, empNumber, Operation.Update, ct);
        var e = await _db.Employees.FirstOrDefaultAsync(x => x.EmpNumber == empNumber && x.PurgedAt == null, ct);
        if (e == null)
        {
            throw new NotFoundApiException();
        }

        var errors = new FieldErrors();
        errors.RequireString("firstName", i.FirstName, EmployeeRules.NameMax);
        errors.RequireString("lastName", i.LastName, EmployeeRules.NameMax);
        errors.OptionalString("middleName", i.MiddleName, EmployeeRules.NameMax);
        errors.OptionalString("employeeId", i.EmployeeId, EmployeeRules.EmployeeIdMax);
        errors.OptionalString("otherId", i.OtherId, EmployeeRules.OtherIdMax);
        errors.OptionalString("drivingLicenseNo", i.DrivingLicenseNo, EmployeeRules.LicenseMax);
        if (i.Gender != null && i.Gender != 1 && i.Gender != 2)
        {
            errors.Add("gender", "Should be 1 (male) or 2 (female)");
        }
        if (!string.IsNullOrEmpty(i.MaritalStatus) && !EmployeeRules.MaritalStatuses.Contains(i.MaritalStatus))
        {
            errors.Add("maritalStatus", "Should be one of: " + string.Join(", ", EmployeeRules.MaritalStatuses));
        }
        DateTime? birthday = ParseOptionalDate(errors, "birthday", i.Birthday);
        DateTime? licenseExpiry = ParseOptionalDate(errors, "drivingLicenseExpiredDate", i.DrivingLicenseExpiredDate);
        errors.ThrowIfAny();

        if (i.NationalityId != null && !await _db.Nationalities.AnyAsync(n => n.Id == i.NationalityId, ct))
        {
            errors.Add("nationalityId", "Invalid");
        }
        if (!string.IsNullOrWhiteSpace(i.EmployeeId))
        {
            await EnsureEmployeeIdFreeAsync(i.EmployeeId.Trim(), empNumber, errors, ct, throwNow: false);
        }
        errors.ThrowIfAny();

        e.FirstName = i.FirstName!.Trim();
        e.MiddleName = i.MiddleName?.Trim() ?? string.Empty;
        e.LastName = i.LastName!.Trim();
        if (!string.IsNullOrWhiteSpace(i.EmployeeId))
        {
            e.EmployeeId = i.EmployeeId.Trim();
        }
        e.OtherId = Clean(i.OtherId);
        e.DrivingLicenseNo = Clean(i.DrivingLicenseNo);
        e.DrivingLicenseExpiredDate = licenseExpiry;
        e.Gender = i.Gender == null ? null : (short)i.Gender.Value;
        e.MaritalStatus = Clean(i.MaritalStatus);
        e.NationCode = i.NationalityId;
        e.Birthday = birthday;
        await _db.SaveChangesAsync(ct);
        return await GetPersonalDetailsAsync(actor, empNumber, ct);
    }

    // ---- job details ---------------------------------------------------------------------------------------------------

    public async Task<JobDetailsView> GetJobDetailsAsync(Actor actor, int empNumber, CancellationToken ct = default)
    {
        await _access.RequireAsync(actor, PimDataGroups.JobDetail, empNumber, Operation.Read, ct);
        var e = await _db.Employees.AsNoTracking().Include(x => x.JobTitle).Include(x => x.JobCategory).Include(x => x.SubDivision).Include(x => x.EmpStatusNav)
            .FirstOrDefaultAsync(x => x.EmpNumber == empNumber && x.PurgedAt == null, ct);
        if (e == null)
        {
            throw new NotFoundApiException();
        }
        return new JobDetailsView(
            e.EmpNumber, FormatDate(e.JoinedDate), Ref(e.JobTitleCode, e.JobTitle?.JobTitleName), Ref(e.EeoCatCode, e.JobCategory?.Name),
            Ref(e.WorkStation, e.SubDivision?.Name), Ref(e.EmpStatus, e.EmpStatusNav?.Name), e.TerminationId);
    }

    public async Task<JobDetailsView> UpdateJobDetailsAsync(Actor actor, int empNumber, JobDetailsInput i, CancellationToken ct = default)
    {
        await _access.RequireAsync(actor, PimDataGroups.JobDetail, empNumber, Operation.Update, ct);
        var e = await _db.Employees.FirstOrDefaultAsync(x => x.EmpNumber == empNumber && x.PurgedAt == null, ct);
        if (e == null)
        {
            throw new NotFoundApiException();
        }

        var errors = new FieldErrors();
        DateTime? joined = ParseOptionalDate(errors, "joinedDate", i.JoinedDate);
        errors.ThrowIfAny();
        if (i.JobTitleId != null && !await _db.JobTitles.AnyAsync(j => j.Id == i.JobTitleId && j.IsDeleted != true, ct))
        {
            errors.Add("jobTitleId", "Invalid");
        }
        if (i.JobCategoryId != null && !await _db.JobCategories.AnyAsync(j => j.Id == i.JobCategoryId, ct))
        {
            errors.Add("jobCategoryId", "Invalid");
        }
        if (i.SubunitId != null && !await _db.Subunits.AnyAsync(s => s.Id == i.SubunitId, ct))
        {
            errors.Add("subunitId", "Invalid");
        }
        if (i.EmploymentStatusId != null && !await _db.EmploymentStatuses.AnyAsync(s => s.Id == i.EmploymentStatusId, ct))
        {
            errors.Add("employmentStatusId", "Invalid");
        }
        errors.ThrowIfAny();

        e.JobTitleCode = i.JobTitleId;
        e.EeoCatCode = i.JobCategoryId;
        e.WorkStation = i.SubunitId;
        e.EmpStatus = i.EmploymentStatusId;
        e.JoinedDate = joined;
        await _db.SaveChangesAsync(ct);
        return await GetJobDetailsAsync(actor, empNumber, ct);
    }

    // ---- helpers -------------------------------------------------------------------------------------------------------

    private async Task EnsureEmployeeIdFreeAsync(string employeeId, int? ignoreEmpNumber, FieldErrors errors, CancellationToken ct, bool throwNow = true)
    {
        var taken = await _db.Employees.AnyAsync(e => e.EmployeeId == employeeId && e.PurgedAt == null && (ignoreEmpNumber == null || e.EmpNumber != ignoreEmpNumber), ct);
        if (taken)
        {
            errors.Add("employeeId", "Employee Id already exists");
            if (throwNow)
            {
                errors.ThrowIfAny();
            }
        }
    }

    private static DateTime? ParseOptionalDate(FieldErrors errors, string field, string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }
        if (!EmployeeRules.TryParseDate(text.Trim(), out var date))
        {
            errors.Add(field, "Should be a date in yyyy-MM-dd format");
            return null;
        }
        return date;
    }

    private static string? FormatDate(DateTime? date) => date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
