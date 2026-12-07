using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Ohrm.Core.Api;
using Ohrm.Core.Authorization;
using Ohrm.Domain;
using Ohrm.Core.Workflow;
using Ohrm.Domain.Entities;

namespace Ohrm.Core.Pim;

public sealed record IdName(int Id, string Name);

public sealed record JobTitleRef(int Id, string Title, bool IsDeleted);

public sealed record SupervisorRef(int EmpNumber, string LastName, string FirstName, string? MiddleName);

/// <summary>EmployeeModel (model=default).</summary>
public sealed record EmployeeBasic(int EmpNumber, string LastName, string FirstName, string? MiddleName, string? EmployeeId, int? TerminationId);

/// <summary>EmployeeDetailedModel (model=detailed).</summary>
public sealed record EmployeeDetailed(
    int EmpNumber, string LastName, string FirstName, string? MiddleName, string? EmployeeId, int? TerminationId,
    JobTitleRef? JobTitle, IdName? Subunit, IdName? EmpStatus, IReadOnlyList<SupervisorRef> Supervisors);

public sealed record EmployeeCreateInput(string? FirstName, string? MiddleName, string? LastName, string? EmployeeId);

public sealed record EmployeeSearch(
    string? Name, string? NameOrId, string? EmployeeId, int? EmpStatusId, int? JobTitleId, int? SubunitId, int? LocationId,
    IReadOnlyList<int>? SupervisorEmpNumbers, string? IncludeEmployees);

public sealed record PersonalDetailsInput(
    string? FirstName, string? MiddleName, string? LastName, string? EmployeeId, string? OtherId, string? DrivingLicenseNo,
    string? DrivingLicenseExpiredDate, int? Gender, string? MaritalStatus, int? NationalityId, string? Birthday);

public sealed record PersonalDetailsView(
    int EmpNumber, string LastName, string FirstName, string? MiddleName, string? EmployeeId, string? OtherId, string? DrivingLicenseNo,
    string? DrivingLicenseExpiredDate, int? Gender, string? MaritalStatus, string? Birthday, int? TerminationId, IdName? Nationality);

public sealed record JobDetailsInput(int? JobTitleId, int? EmpStatusId, int? JobCategoryId, int? SubunitId, int? LocationId, string? JoinedDate);

public sealed record SubunitRef(int Id, string Name, string? UnitId);

public sealed record TerminationBrief(int Id, string Date);

public sealed record JobDetailsView(
    int EmpNumber, string? JoinedDate, JobTitleRef? JobTitle, IdName? EmpStatus, IdName? JobCategory, SubunitRef? Subunit, IdName? Location,
    TerminationBrief? EmployeeTerminationRecord);

/// <summary>Pure rules for PIM input, kept separate so they can be tested without a database.</summary>
public static class EmployeeRules
{
    public const int NameMax = 30;
    public const int EmployeeIdMax = 10;
    public const int PersonalEmployeeIdMax = 50;
    public const int OtherIdMax = 100;
    public const int LicenseMax = 100;
    public const int MaritalStatusMax = 20;
    public const int FilterNameMax = 100;
    public static readonly string[] IncludeModes = { "onlyCurrent", "currentAndPast", "onlyPast" };
    public static readonly string[] IncludeKeys = { "1", "2", "3" };

    /// <summary>The sort fields of the employee list; the default is employee.lastName.</summary>
    public static readonly IReadOnlyCollection<string> SortFields = new[]
    {
        "employee.lastName", "employee.firstName", "employee.middleName", "employee.empNumber", "employee.employeeId",
        "jobTitle.jobTitleName", "empStatus.name", "subunit.name", "supervisor.firstName",
    };

    public static bool TryParseDate(string? text, out DateTime date)
    {
        return DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }

    /// <summary>The includeEmployees filter accepts the names or the keys 1/2/3 of EmployeeSearchFilterParams::INCLUDE_EMPLOYEES_MAP; null means onlyCurrent.</summary>
    public static bool TryNormalizeInclude(string? value, out string mode)
    {
        mode = "onlyCurrent";
        if (string.IsNullOrEmpty(value))
        {
            return true;
        }
        var index = Array.IndexOf(IncludeKeys, value);
        if (index >= 0)
        {
            mode = IncludeModes[index == 0 ? 0 : index == 1 ? 1 : 2];
            return true;
        }
        if (IncludeModes.Contains(value))
        {
            mode = value;
            return true;
        }
        return false;
    }
}

// ------------------------------------------------------------------------------------------------------------------------
// Employees, following OrangeHRM 5.9.1 (EmployeeAPI, EmployeeCountAPI, EmployeePersonalDetailAPI, EmployeeJobDetailAPI,
// WorkShiftEmployeeAPI). Scope: the "accessible employees" of EmployeeAccessService (own record, Admin all, Supervisor direct subordinates).
// ------------------------------------------------------------------------------------------------------------------------
public sealed class EmployeeService
{
    private readonly OhrmDbContext _db;
    private readonly EmployeeAccessService _access;
    private readonly UserWorkflowService _workflow;

    public EmployeeService(OhrmDbContext db, EmployeeAccessService access, UserWorkflowService workflow)
    {
        _db = db;
        _access = access;
        _workflow = workflow;
    }

    private static IdName? Ref(int? id, string? name) => id == null ? null : new IdName(id.Value, name ?? string.Empty);

    // ---- search --------------------------------------------------------------------------------------------------------

    /// <summary>EmployeeDao::getEmployeeListQueryBuilderWrapper: filters only, no scope and no sorting.</summary>
    private async Task<IQueryable<Employee>> BuildQueryAsync(EmployeeSearch f, IReadOnlyCollection<int>? employeeNumbers, CancellationToken ct)
    {
        IQueryable<Employee> query = _db.Employees.AsNoTracking().Where(e => e.PurgedAt == null);

        if (!EmployeeRules.TryNormalizeInclude(f.IncludeEmployees, out var mode))
        {
            throw new InvalidParamApiException("includeEmployees", "Invalid");
        }
        if (mode == "onlyCurrent")
        {
            query = query.Where(e => e.TerminationId == null);
        }
        else if (mode == "onlyPast")
        {
            query = query.Where(e => e.TerminationId != null);
        }

        if (f.Name != null)
        {
            var n = f.Name;
            query = query.Where(e => e.FirstName.Contains(n) || e.LastName.Contains(n) || e.MiddleName.Contains(n)
                || (e.FirstName + " " + e.LastName).Contains(n) || (e.FirstName + " " + e.MiddleName + " " + e.LastName).Contains(n));
        }
        if (f.NameOrId != null)
        {
            var n = f.NameOrId;
            query = query.Where(e => e.FirstName.Contains(n) || e.LastName.Contains(n) || e.MiddleName.Contains(n)
                || (e.EmployeeId != null && e.EmployeeId.Contains(n))
                || (e.FirstName + " " + e.LastName).Contains(n) || (e.FirstName + " " + e.MiddleName + " " + e.LastName).Contains(n));
        }
        if (f.EmployeeId != null)
        {
            var id = f.EmployeeId;
            query = query.Where(e => e.EmployeeId == id);
        }
        if (f.SubunitId != null)
        {
            var root = await _db.Subunits.AsNoTracking().FirstOrDefaultAsync(s => s.Id == f.SubunitId, ct);
            if (root?.Lft == null || root.Rgt == null)
            {
                query = query.Where(e => false);
            }
            else
            {
                var lft = root.Lft;
                var rgt = root.Rgt;
                var chain = _db.Subunits.Where(s => s.Lft >= lft && s.Rgt <= rgt).Select(s => (int?)s.Id);
                query = query.Where(e => chain.Contains(e.WorkStation));
            }
        }
        if (f.LocationId != null)
        {
            var location = f.LocationId.Value;
            query = query.Where(e => _db.EmpLocationses.Any(l => l.EmpNumber == e.EmpNumber && l.LocationId == location));
        }
        if (f.EmpStatusId != null)
        {
            var status = f.EmpStatusId;
            query = query.Where(e => e.EmpStatus == status);
        }
        if (f.JobTitleId != null)
        {
            var title = f.JobTitleId;
            query = query.Where(e => e.JobTitleCode == title);
        }
        if (employeeNumbers != null)
        {
            var numbers = employeeNumbers.ToList();
            query = query.Where(e => numbers.Contains(e.EmpNumber));
        }
        if (f.SupervisorEmpNumbers != null)
        {
            var sups = f.SupervisorEmpNumbers.ToList();
            query = query.Where(e => _db.ReportTos.Any(r => r.ErepSubEmpNumber == e.EmpNumber && sups.Contains(r.ErepSupEmpNumber)));
        }
        return query;
    }

    private IQueryable<Employee> Sort(IQueryable<Employee> query, ListQuery q)
    {
        var desc = q.Descending;
        IOrderedQueryable<Employee> ordered = q.SortField switch
        {
            "employee.firstName" => desc ? query.OrderByDescending(e => e.FirstName) : query.OrderBy(e => e.FirstName),
            "employee.middleName" => desc ? query.OrderByDescending(e => e.MiddleName) : query.OrderBy(e => e.MiddleName),
            "employee.empNumber" => desc ? query.OrderByDescending(e => e.EmpNumber) : query.OrderBy(e => e.EmpNumber),
            "employee.employeeId" => desc ? query.OrderByDescending(e => e.EmployeeId) : query.OrderBy(e => e.EmployeeId),
            "jobTitle.jobTitleName" => desc ? query.OrderByDescending(e => e.JobTitle!.JobTitleName) : query.OrderBy(e => e.JobTitle!.JobTitleName),
            "empStatus.name" => desc ? query.OrderByDescending(e => e.EmpStatusNav!.Name) : query.OrderBy(e => e.EmpStatusNav!.Name),
            "subunit.name" => desc ? query.OrderByDescending(e => e.SubDivision!.Name) : query.OrderBy(e => e.SubDivision!.Name),
            "supervisor.firstName" => desc
                ? query.OrderByDescending(e => _db.ReportTos.Where(r => r.ErepSubEmpNumber == e.EmpNumber).Select(r => r.Supervisor.FirstName).Min())
                : query.OrderBy(e => _db.ReportTos.Where(r => r.ErepSubEmpNumber == e.EmpNumber).Select(r => r.Supervisor.FirstName).Min()),
            _ => desc ? query.OrderByDescending(e => e.LastName) : query.OrderBy(e => e.LastName),
        };
        return ordered.ThenBy(e => e.EmpNumber);
    }

    private async Task<PagedResult<object>> PageAsync(IQueryable<Employee> query, ListQuery q, bool detailed, Func<Employee, object>? shape, CancellationToken ct)
    {
        var total = await query.CountAsync(ct);
        var paged = Sort(query, q).Skip(q.Offset);
        if (!q.Unlimited)
        {
            paged = paged.Take(q.Limit);
        }
        var rows = detailed
            ? await paged.Include(e => e.JobTitle).Include(e => e.SubDivision).Include(e => e.EmpStatusNav).ToListAsync(ct)
            : await paged.ToListAsync(ct);

        Dictionary<int, IReadOnlyList<SupervisorRef>> supervisors = new();
        if (detailed)
        {
            var ids = rows.Select(r => r.EmpNumber).ToList();
            var links = await _db.ReportTos.AsNoTracking().Include(r => r.Supervisor).Where(r => ids.Contains(r.ErepSubEmpNumber)).ToListAsync(ct);
            supervisors = links.GroupBy(l => l.ErepSubEmpNumber).ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<SupervisorRef>)g.Select(l => new SupervisorRef(l.Supervisor.EmpNumber, l.Supervisor.LastName, l.Supervisor.FirstName, l.Supervisor.MiddleName)).ToList());
        }
        var items = rows.Select(e => shape != null ? shape(e) : detailed ? (object)ToDetailed(e, supervisors.GetValueOrDefault(e.EmpNumber) ?? Array.Empty<SupervisorRef>()) : ToBasic(e)).ToList();
        return new PagedResult<object>(items, total);
    }

    private static EmployeeBasic ToBasic(Employee e) => new EmployeeBasic(e.EmpNumber, e.LastName, e.FirstName, e.MiddleName, e.EmployeeId, e.TerminationId);

    private static EmployeeDetailed ToDetailed(Employee e, IReadOnlyList<SupervisorRef> supervisors)
    {
        return new EmployeeDetailed(
            e.EmpNumber, e.LastName, e.FirstName, e.MiddleName, e.EmployeeId, e.TerminationId,
            e.JobTitle == null ? null : new JobTitleRef(e.JobTitle.Id, e.JobTitle.JobTitleName, e.JobTitle.IsDeleted == true),
            Ref(e.WorkStation, e.SubDivision?.Name), Ref(e.EmpStatus, e.EmpStatusNav?.Name), supervisors);
    }

    // ---- EmployeeAPI ---------------------------------------------------------------------------------------------------

    /// <summary>GET /pim/employees: with an empNumber filter only that employee (which must be accessible), otherwise the accessible employees.</summary>
    public async Task<PagedResult<object>> ListAsync(Actor actor, ListQuery q, EmployeeSearch f, int? empNumber, bool detailed, CancellationToken ct = default)
    {
        IReadOnlyCollection<int>? numbers;
        if (empNumber != null)
        {
            await _access.RequireAccessibleAsync(actor, empNumber.Value, "empNumber", ct);
            numbers = new[] { empNumber.Value };
        }
        else
        {
            var scope = await _access.GetScopeAsync(actor, ct);
            numbers = scope.All ? null : scope.EmpNumbers.ToList();
        }
        return await PageAsync(await BuildQueryAsync(f, numbers, ct), q, detailed, null, ct);
    }

    /// <summary>The employees matching a subunit/location filter (any scope), sorted and paged; used by the leave entitlement screens.</summary>
    public async Task<PagedResult<EmployeeBasic>> ListFilteredAsync(ListQuery q, int? subunitId, int? locationId, CancellationToken ct = default)
    {
        var search = new EmployeeSearch(null, null, null, null, null, subunitId, locationId, null, null);
        var page = await PageAsync(await BuildQueryAsync(search, null, ct), q, false, null, ct);
        return new PagedResult<EmployeeBasic>(page.Items.Cast<EmployeeBasic>().ToList(), page.Total);
    }

    /// <summary>getEmpNumbersByFilterParams: the numbers of all matching employees (no paging).</summary>
    public async Task<List<int>> GetEmpNumbersAsync(int? subunitId, int? locationId, CancellationToken ct = default)
    {
        var search = new EmployeeSearch(null, null, null, null, null, subunitId, locationId, null, null);
        return await (await BuildQueryAsync(search, null, ct)).Select(e => e.EmpNumber).ToListAsync(ct);
    }

    public async Task<EmployeeBasic?> GetBasicAsync(int empNumber, CancellationToken ct = default)
    {
        var e = await _db.Employees.AsNoTracking().FirstOrDefaultAsync(x => x.EmpNumber == empNumber && x.PurgedAt == null, ct);
        return e == null ? null : ToBasic(e);
    }

    /// <summary>GET /pim/employees/count (EmployeeCountAPI): not limited to the accessible employees.</summary>
    public async Task<int> CountAsync(EmployeeSearch f, CancellationToken ct = default)
    {
        return await (await BuildQueryAsync(f, null, ct)).CountAsync(ct);
    }

    /// <summary>GET /admin/work-shifts/employees (WorkShiftEmployeeAPI): employees (any scope) that have no work shift yet.</summary>
    public async Task<PagedResult<object>> AvailableForWorkShiftAsync(ListQuery q, string? nameOrId, CancellationToken ct = default)
    {
        var search = new EmployeeSearch(null, nameOrId, null, null, null, null, null, null, null);
        var query = (await BuildQueryAsync(search, null, ct)).Where(e => !_db.EmployeeWorkShifts.Any(w => w.EmpNumber == e.EmpNumber));
        return await PageAsync(query, q, false, null, ct);
    }

    /// <summary>The employees of the scope (Admin: all) that are not in <paramref name="exclude"/>, as EmployeeAllowedReportToEmployeeModel.</summary>
    public async Task<PagedResult<EmployeeBasic>> ListExcludingAsync(ListQuery q, string? nameOrId, EmployeeScope scope, IReadOnlyCollection<int> exclude, CancellationToken ct = default)
    {
        IReadOnlyCollection<int>? numbers = scope.All ? null : scope.EmpNumbers.Except(exclude).ToList();
        var query = await BuildQueryAsync(new EmployeeSearch(null, nameOrId, null, null, null, null, null, null, null), numbers, ct);
        var banned = exclude.ToList();
        query = query.Where(e => !banned.Contains(e.EmpNumber));
        var page = await PageAsync(query, q, false, null, ct);
        return new PagedResult<EmployeeBasic>(page.Items.Cast<EmployeeBasic>().ToList(), page.Total);
    }

    public async Task<object> GetAsync(Actor actor, int empNumber, bool detailed, CancellationToken ct = default)
    {
        await _access.RequireAccessibleAsync(actor, empNumber, "empNumber", ct);
        var query = _db.Employees.AsNoTracking().Where(e => e.EmpNumber == empNumber);
        if (!detailed)
        {
            var basic = await query.FirstOrDefaultAsync(ct);
            return basic == null ? throw new NotFoundApiException() : ToBasic(basic);
        }
        var e = await query.Include(x => x.JobTitle).Include(x => x.SubDivision).Include(x => x.EmpStatusNav).FirstOrDefaultAsync(ct);
        if (e == null)
        {
            throw new NotFoundApiException();
        }
        var sups = await _db.ReportTos.AsNoTracking().Include(r => r.Supervisor).Where(r => r.ErepSubEmpNumber == empNumber)
            .Select(r => new SupervisorRef(r.Supervisor.EmpNumber, r.Supervisor.LastName, r.Supervisor.FirstName, r.Supervisor.MiddleName)).ToListAsync(ct);
        return ToDetailed(e, sups);
    }

    /// <summary>POST /pim/employees. The employee id is only what the client sent (the UI proposes the next id); empty means null.</summary>
    public async Task<EmployeeBasic> CreateAsync(Actor actor, EmployeeCreateInput input, CancellationToken ct = default)
    {
        var errors = new FieldErrors();
        errors.RequireString("firstName", input.FirstName, EmployeeRules.NameMax);
        errors.RequireString("lastName", input.LastName, EmployeeRules.NameMax);
        errors.OptionalString("middleName", input.MiddleName, EmployeeRules.NameMax);
        errors.OptionalString("employeeId", input.EmployeeId, EmployeeRules.EmployeeIdMax);
        errors.ThrowIfAny();
        if (!string.IsNullOrEmpty(input.EmployeeId) && await _db.Employees.AnyAsync(e => e.EmployeeId == input.EmployeeId && e.PurgedAt == null, ct))
        {
            throw new InvalidParamApiException("employeeId", "Already exists");
        }
        if (!await _workflow.IsActionAllowedAsync(actor, Flows.Employee, EmployeeStates.NotExist, FlowActions.Employee.Add, ct: ct))
        {
            throw new BadRequestApiException("Logged in User Not Allowed to Create an Employee");
        }

        var entity = new Employee
        {
            FirstName = input.FirstName!,
            MiddleName = input.MiddleName ?? string.Empty,
            LastName = input.LastName!,
            EmployeeId = string.IsNullOrEmpty(input.EmployeeId) ? null : input.EmployeeId,
        };
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        _db.Employees.Add(entity);
        await _db.SaveChangesAsync(ct);
        // IDGeneratorService::incrementId keeps the legacy hs_hr_unique_id counter in step with the new employee.
        var counter = await _db.UniqueIds.FirstOrDefaultAsync(u => u.TableName == "hs_hr_employee" && u.FieldName == "emp_number", ct);
        if (counter != null)
        {
            counter.LastId += 1;
            await _db.SaveChangesAsync(ct);
        }
        await tx.CommitAsync(ct);
        return ToBasic(entity);
    }

    /// <summary>DELETE /pim/employees: the user's own record cannot be deleted; the workflow must allow deleting active or terminated employees.</summary>
    public async Task<IReadOnlyList<int>> DeleteAsync(Actor actor, IReadOnlyList<int> empNumbers, CancellationToken ct = default)
    {
        var allowed = await _workflow.IsActionAllowedAsync(actor, Flows.Employee, EmployeeStates.Active, FlowActions.Employee.DeleteActive, ct: ct)
            || await _workflow.IsActionAllowedAsync(actor, Flows.Employee, EmployeeStates.Terminated, FlowActions.Employee.DeleteTerminated, ct: ct);
        if (!allowed)
        {
            throw new BadRequestApiException("Not allowed to delete employees");
        }
        if (actor.OwnEmpNumber != null && empNumbers.Contains(actor.OwnEmpNumber.Value))
        {
            throw new InvalidParamApiException("ids", "Invalid");
        }
        var ids = empNumbers.ToList();
        var existing = await _db.Employees.Where(e => ids.Contains(e.EmpNumber) && e.PurgedAt == null).ToListAsync(ct);
        if (existing.Count == 0)
        {
            throw new NotFoundApiException();
        }
        if (!await _access.AreAccessibleAsync(actor, existing.Select(e => e.EmpNumber).ToList(), ct))
        {
            throw new BadRequestApiException("Employees not accessible");
        }
        var numbers = existing.Select(e => e.EmpNumber).ToList();
        // The schema has no ON DELETE CASCADE here, so the rows that hang on the employee are removed first.
        var links = await _db.ReportTos.Where(r => numbers.Contains(r.ErepSupEmpNumber) || numbers.Contains(r.ErepSubEmpNumber)).ToListAsync(ct);
        var terminations = await _db.EmployeeTerminationRecords.Where(t => t.EmpNumber != null && numbers.Contains(t.EmpNumber.Value)).ToListAsync(ct);
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            foreach (var row in existing)
            {
                row.TerminationId = null;
            }
            await _db.SaveChangesAsync(ct);
            _db.ReportTos.RemoveRange(links);
            _db.EmployeeTerminationRecords.RemoveRange(terminations);
            _db.Employees.RemoveRange(existing);
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new BadRequestApiException("Cannot delete: the employee is in use");
        }
        return numbers;
    }

    // ---- personal details ----------------------------------------------------------------------------------------------

    public async Task<PersonalDetailsView> GetPersonalDetailsAsync(Actor actor, int empNumber, CancellationToken ct = default)
    {
        await _access.RequireAccessibleAsync(actor, empNumber, "empNumber", ct);
        var e = await _db.Employees.AsNoTracking().Include(x => x.Nationality).FirstOrDefaultAsync(x => x.EmpNumber == empNumber, ct);
        if (e == null)
        {
            throw new NotFoundApiException();
        }
        return ToPersonal(e);
    }

    private static PersonalDetailsView ToPersonal(Employee e)
    {
        return new PersonalDetailsView(
            e.EmpNumber, e.LastName, e.FirstName, e.MiddleName, e.EmployeeId, e.OtherId, e.DrivingLicenseNo, FormatDate(e.DrivingLicenseExpiredDate),
            e.Gender, e.MaritalStatus, FormatDate(e.Birthday), e.TerminationId, Ref(e.NationCode, e.Nationality?.Name));
    }

    public async Task<PersonalDetailsView> UpdatePersonalDetailsAsync(Actor actor, int empNumber, PersonalDetailsInput i, CancellationToken ct = default)
    {
        var errors = new FieldErrors();
        errors.RequireString("firstName", i.FirstName, EmployeeRules.NameMax);
        errors.RequireString("lastName", i.LastName, EmployeeRules.NameMax);
        errors.OptionalString("middleName", i.MiddleName, EmployeeRules.NameMax);
        errors.OptionalString("employeeId", i.EmployeeId, EmployeeRules.PersonalEmployeeIdMax);
        errors.OptionalString("otherId", i.OtherId, EmployeeRules.OtherIdMax);
        errors.OptionalString("drivingLicenseNo", i.DrivingLicenseNo, EmployeeRules.LicenseMax);
        errors.OptionalString("maritalStatus", i.MaritalStatus, EmployeeRules.MaritalStatusMax);
        if (i.Gender != null && i.Gender != 1 && i.Gender != 2)
        {
            errors.Add("gender", "Should be 1 (male) or 2 (female)");
        }
        if (i.NationalityId != null && i.NationalityId <= 0)
        {
            errors.Add("nationalityId", "Should be a positive number");
        }
        DateTime? birthday = ParseOptionalDate(errors, "birthday", i.Birthday);
        DateTime? licenseExpiry = ParseOptionalDate(errors, "drivingLicenseExpiredDate", i.DrivingLicenseExpiredDate);
        errors.ThrowIfAny();
        await _access.RequireAccessibleAsync(actor, empNumber, "empNumber", ct);

        var e = await _db.Employees.FirstOrDefaultAsync(x => x.EmpNumber == empNumber, ct);
        if (e == null)
        {
            throw new NotFoundApiException();
        }
        if (i.NationalityId != null && !await _db.Nationalities.AnyAsync(n => n.Id == i.NationalityId, ct))
        {
            throw new InvalidParamApiException("nationalityId", "Invalid");
        }
        e.FirstName = i.FirstName!;
        e.MiddleName = i.MiddleName ?? string.Empty;
        e.LastName = i.LastName!;
        e.EmployeeId = string.IsNullOrEmpty(i.EmployeeId) ? null : i.EmployeeId;
        e.OtherId = i.OtherId ?? string.Empty;
        e.DrivingLicenseNo = i.DrivingLicenseNo ?? string.Empty;
        e.DrivingLicenseExpiredDate = licenseExpiry;
        e.Gender = i.Gender == null ? null : (short)i.Gender.Value;
        e.MaritalStatus = i.MaritalStatus ?? string.Empty;
        e.Birthday = birthday;
        e.NationCode = i.NationalityId;
        await _db.SaveChangesAsync(ct);
        return await GetPersonalDetailsAsync(actor, empNumber, ct);
    }

    // ---- job details ---------------------------------------------------------------------------------------------------

    public async Task<JobDetailsView> GetJobDetailsAsync(Actor actor, int empNumber, CancellationToken ct = default)
    {
        await _access.RequireAccessibleAsync(actor, empNumber, "empNumber", ct);
        var e = await _db.Employees.AsNoTracking().Include(x => x.JobTitle).Include(x => x.JobCategory).Include(x => x.SubDivision).Include(x => x.EmpStatusNav)
            .FirstOrDefaultAsync(x => x.EmpNumber == empNumber, ct);
        if (e == null)
        {
            throw new NotFoundApiException();
        }
        var location = await _db.EmpLocationses.AsNoTracking().Include(l => l.Location).Where(l => l.EmpNumber == empNumber).FirstOrDefaultAsync(ct);
        var termination = e.TerminationId == null ? null : await _db.EmployeeTerminationRecords.AsNoTracking().FirstOrDefaultAsync(t => t.Id == e.TerminationId, ct);
        return new JobDetailsView(
            e.EmpNumber, FormatDate(e.JoinedDate),
            e.JobTitle == null ? null : new JobTitleRef(e.JobTitle.Id, e.JobTitle.JobTitleName, e.JobTitle.IsDeleted == true),
            Ref(e.EmpStatus, e.EmpStatusNav?.Name), Ref(e.EeoCatCode, e.JobCategory?.Name),
            e.SubDivision == null ? null : new SubunitRef(e.SubDivision.Id, e.SubDivision.Name, e.SubDivision.UnitId),
            location == null ? null : new IdName(location.Location.Id, location.Location.Name),
            termination == null ? null : new TerminationBrief(termination.Id, FormatDate(termination.Date)!));
    }

    public async Task<JobDetailsView> UpdateJobDetailsAsync(Actor actor, int empNumber, JobDetailsInput i, CancellationToken ct = default)
    {
        var errors = new FieldErrors();
        DateTime? joined = ParseOptionalDate(errors, "joinedDate", i.JoinedDate);
        foreach (var (field, value) in new[] { ("jobTitleId", i.JobTitleId), ("empStatusId", i.EmpStatusId), ("jobCategoryId", i.JobCategoryId), ("subunitId", i.SubunitId), ("locationId", i.LocationId) })
        {
            if (value != null && value <= 0)
            {
                errors.Add(field, "Should be a positive number");
            }
        }
        errors.ThrowIfAny();
        await _access.RequireAccessibleAsync(actor, empNumber, "empNumber", ct);

        var e = await _db.Employees.FirstOrDefaultAsync(x => x.EmpNumber == empNumber, ct);
        if (e == null)
        {
            throw new NotFoundApiException();
        }
        if (i.JobTitleId != null && !await _db.JobTitles.AnyAsync(j => j.Id == i.JobTitleId, ct))
        {
            errors.Add("jobTitleId", "Invalid");
        }
        if (i.EmpStatusId != null && !await _db.EmploymentStatuses.AnyAsync(s => s.Id == i.EmpStatusId, ct))
        {
            errors.Add("empStatusId", "Invalid");
        }
        if (i.JobCategoryId != null && !await _db.JobCategories.AnyAsync(j => j.Id == i.JobCategoryId, ct))
        {
            errors.Add("jobCategoryId", "Invalid");
        }
        if (i.SubunitId != null && !await _db.Subunits.AnyAsync(s => s.Id == i.SubunitId, ct))
        {
            errors.Add("subunitId", "Invalid");
        }
        if (i.LocationId != null && !await _db.Locations.AnyAsync(l => l.Id == i.LocationId, ct))
        {
            errors.Add("locationId", "Invalid");
        }
        errors.ThrowIfAny();

        e.JoinedDate = joined;
        e.JobTitleCode = i.JobTitleId;
        e.EmpStatus = i.EmpStatusId;
        e.EeoCatCode = i.JobCategoryId;
        e.WorkStation = i.SubunitId;
        // setLocationById: the employee has at most one location, which is replaced.
        var locations = await _db.EmpLocationses.Where(l => l.EmpNumber == empNumber).ToListAsync(ct);
        _db.EmpLocationses.RemoveRange(locations);
        if (i.LocationId != null)
        {
            _db.EmpLocationses.Add(new EmpLocations { EmpNumber = empNumber, LocationId = i.LocationId.Value });
        }
        await _db.SaveChangesAsync(ct);
        return await GetJobDetailsAsync(actor, empNumber, ct);
    }

    // ---- helpers -------------------------------------------------------------------------------------------------------

    private static DateTime? ParseOptionalDate(FieldErrors errors, string field, string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }
        if (!EmployeeRules.TryParseDate(text, out var date))
        {
            errors.Add(field, "Should be a date in yyyy-MM-dd format");
            return null;
        }
        return date;
    }

    private static string? FormatDate(DateTime? date) => date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
