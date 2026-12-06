using System.Globalization;
using Ohrm.Core.Api;
using Ohrm.Core.Authorization;
using Ohrm.Core.Pim;
using Ohrm.Domain;
using Ohrm.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ohrm.Core.Leave;

public sealed record EntitlementEmployee(int EmpNumber, string LastName, string FirstName, string? MiddleName, string? EmployeeId, int? TerminationId);

public sealed record EntitlementLeaveType(int Id, string Name, bool Deleted);

public sealed record EntitlementTypeRef(int Id, string Name);

/// <summary>LeaveEntitlementModel (model=default).</summary>
public sealed record LeaveEntitlementView(
    int Id, EntitlementEmployee Employee, double Entitlement, double DaysUsed, EntitlementLeaveType LeaveType, string FromDate, string? ToDate,
    string? CreditedDate, EntitlementTypeRef EntitlementType, bool Deleted, bool Deletable);

public sealed record UsageBreakdown(double Entitlement, double Used, double Scheduled, double Pending, double Taken, double Balance);

/// <summary>LeaveEntitlementSummaryModel (model=summary).</summary>
public sealed record LeaveEntitlementSummaryView(int Id, UsageBreakdown UsageBreakdown, EntitlementLeaveType LeaveType, string FromDate, string? ToDate);

public sealed record EntitlementAmount(double Current, double UpdateAs);

/// <summary>EmployeeLeaveEntitlementModel / BulkLeaveEntitlementMatchingEmployeeModel.</summary>
public sealed record EmployeeEntitlementView(int EmpNumber, string LastName, string FirstName, string? MiddleName, string? EmployeeId, int? TerminationId, EntitlementAmount Entitlement);

public sealed record EntitlementValidation(bool Valid, double DaysUsed);

public sealed record EntitlementListResult(IReadOnlyList<object> Items, int Total, double? Sum, string FromDate, string ToDate, int? EmpNumber);

public sealed record EntitlementCreateInput(
    bool? BulkAssign, int? LeaveTypeId, string? FromDate, string? ToDate, decimal? Entitlement, int? EmpNumber, int? LocationId, int? SubunitId);

public sealed record BulkCreateResult(IReadOnlyList<LeaveEntitlementView> Items, int Count);

// ------------------------------------------------------------------------------------------------------------------------
// The entitlement endpoints, following OrangeHRM 5.9.1 LeaveEntitlementAPI, EmployeeLeaveEntitlementAPI and
// ValidationLeaveEntitlementValueAPI. Rules: leaveTypeId must exist; fromDate (yyyy-MM-dd) must be before toDate; the entitlement is zero or
// positive; with a single employee the employee must be accessible (422); an entitlement of an employee the user cannot reach is 403;
// delete needs every entitlement deletable (400 otherwise). The list defaults to the user's own employee and the current leave period, and
// leaveTypeDeleted is a mandatory parameter there (plain parameter rules are mandatory in the original's validator).
// ------------------------------------------------------------------------------------------------------------------------
public sealed class LeaveEntitlementEndpointService
{
    public static readonly string[] Models = { "default", "summary" };

    private readonly OhrmDbContext _db;
    private readonly LeaveEntitlementService _service;
    private readonly LeavePeriodService _periods;
    private readonly EmployeeAccessService _access;
    private readonly EmployeeService _employees;

    public LeaveEntitlementEndpointService(OhrmDbContext db, LeaveEntitlementService service, LeavePeriodService periods, EmployeeAccessService access, EmployeeService employees)
    {
        _db = db;
        _service = service;
        _periods = periods;
        _access = access;
        _employees = employees;
    }

    private static string Ymd(DateTime d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    // ---- views ---------------------------------------------------------------------------------------------------------

    public static LeaveEntitlementView ToView(LeaveEntitlement e)
    {
        return new LeaveEntitlementView(
            (int)e.Id,
            new EntitlementEmployee(e.Employee.EmpNumber, e.Employee.LastName, e.Employee.FirstName, e.Employee.MiddleName, e.Employee.EmployeeId, e.Employee.TerminationId),
            (double)e.NoOfDays, (double)e.DaysUsed,
            new EntitlementLeaveType((int)e.LeaveType.Id, e.LeaveType.Name, e.LeaveType.Deleted),
            Ymd(e.FromDate), e.ToDate == null ? null : Ymd(e.ToDate.Value), e.CreditedDate == null ? null : Ymd(e.CreditedDate.Value),
            new EntitlementTypeRef((int)e.EntitlementTypeNav.Id, e.EntitlementTypeNav.Name), e.Deleted, LeaveEntitlementService.IsDeletable(e));
    }

    private async Task<object> ToModelAsync(LeaveEntitlement e, string model, CancellationToken ct)
    {
        if (model != "summary")
        {
            return ToView(e);
        }
        var balance = await _service.GetLeaveBalanceAsync(e.EmpNumber, (int)e.LeaveTypeId, e.FromDate, e.ToDate, ct);
        return new LeaveEntitlementSummaryView(
            (int)e.Id,
            new UsageBreakdown((double)balance.Entitled, (double)balance.Used, (double)balance.Scheduled, (double)balance.Pending, (double)balance.Taken, (double)balance.Balance),
            new EntitlementLeaveType((int)e.LeaveType.Id, e.LeaveType.Name, e.LeaveType.Deleted),
            balance.YmdAsAtDate, balance.YmdEndDate);
    }

    // ---- validation helpers --------------------------------------------------------------------------------------------

    private static DateTime? ParseDate(FieldErrors errors, string field, string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            errors.Add(field, "Required");
            return null;
        }
        if (!EmployeeRules.TryParseDate(text, out var date))
        {
            errors.Add(field, "Should be a date in yyyy-MM-dd format");
            return null;
        }
        return date;
    }

    private async Task CheckLeaveTypeAsync(FieldErrors errors, int? leaveTypeId, CancellationToken ct)
    {
        if (leaveTypeId is null or <= 0)
        {
            errors.Add("leaveTypeId", leaveTypeId == null ? "Required" : "Should be a positive number");
        }
        else if (!await _db.LeaveTypes.AnyAsync(t => t.Id == (uint)leaveTypeId.Value, ct))
        {
            errors.Add("leaveTypeId", "Invalid");
        }
    }

    private async Task<(DateTime From, DateTime To)> DefaultRangeAsync(CancellationToken ct)
    {
        var current = await _periods.GetCurrentLeavePeriodAsync(ct) ?? throw new BadRequestApiException("Leave Period Start Date Is Not Defined.");
        return (current.StartDate, current.EndDate);
    }

    private async Task CheckAccessibleEntitlementAsync(Actor actor, LeaveEntitlement e, CancellationToken ct)
    {
        if (!await _access.IsAccessibleAsync(actor, e.EmpNumber, ct))
        {
            throw new ForbiddenApiException();
        }
    }

    // ---- LeaveEntitlementAPI -------------------------------------------------------------------------------------------

    public async Task<object> GetOneAsync(Actor actor, int id, string model, CancellationToken ct = default)
    {
        var e = await _service.GetAsync(id, ct) ?? throw new NotFoundApiException();
        await CheckAccessibleEntitlementAsync(actor, e, ct);
        return await ToModelAsync(e, model, ct);
    }

    public async Task<EntitlementListResult> ListAsync(
        Actor actor, ListQuery q, int? empNumber, int? leaveTypeId, string? fromDate, string? toDate, bool? leaveTypeDeleted, string model, CancellationToken ct = default)
    {
        var errors = new FieldErrors();
        if (leaveTypeDeleted == null)
        {
            errors.Add("leaveTypeDeleted", "Required");
        }
        DateTime? from = null, to = null;
        if (fromDate != null || toDate != null)
        {
            from = ParseDate(errors, "fromDate", fromDate);
            to = ParseDate(errors, "toDate", toDate);
            if (from != null && to != null && from >= to)
            {
                errors.Add("fromDate", "Should be before the to date");
            }
        }
        if (leaveTypeId != null)
        {
            await CheckLeaveTypeAsync(errors, leaveTypeId, ct);
        }
        errors.ThrowIfAny();
        var emp = empNumber ?? actor.OwnEmpNumber;
        if (empNumber != null)
        {
            await _access.RequireAccessibleAsync(actor, empNumber.Value, "empNumber", ct);
        }
        if (from == null || to == null)
        {
            (var f, var t) = await DefaultRangeAsync(ct);
            from ??= f;
            to ??= t;
        }

        var search = new EntitlementSearch(emp, null, leaveTypeId, from, to, leaveTypeDeleted);
        var page = await _service.SearchAsync(search, q, ct);
        var sum = await _service.SumAsync(search, ct);
        var items = new List<object>();
        foreach (var e in page.Items)
        {
            items.Add(await ToModelAsync(e, model, ct));
        }
        return new EntitlementListResult(items, page.Total, sum == null ? null : (double)sum, Ymd(from.Value), Ymd(to.Value), emp);
    }

    public async Task<LeaveEntitlementView> CreateAsync(Actor actor, EntitlementCreateInput i, CancellationToken ct = default)
    {
        var (from, to, entitlement) = await ValidateCreateAsync(actor, i, ct);
        var created = await _service.AddEntitlementForEmployeeAsync(actor.User.UserId, i.EmpNumber!.Value, i.LeaveTypeId!.Value, from, to, entitlement, ct);
        return ToView(created);
    }

    public async Task<BulkCreateResult> BulkCreateAsync(Actor actor, EntitlementCreateInput i, CancellationToken ct = default)
    {
        var (from, to, entitlement) = await ValidateCreateAsync(actor, i, ct);
        var empNumbers = await _employees.GetEmpNumbersAsync(i.SubunitId, i.LocationId, ct);
        var (entitlements, saved) = await _service.BulkAssignAsync(actor.User.UserId, empNumbers, i.LeaveTypeId!.Value, from, to, entitlement, ct);
        var views = new List<LeaveEntitlementView>();
        foreach (var e in entitlements)
        {
            views.Add(ToView((await _service.GetAsync((int)e.Id, ct))!));
        }
        return new BulkCreateResult(views, saved);
    }

    private async Task<(DateTime From, DateTime To, decimal Entitlement)> ValidateCreateAsync(Actor actor, EntitlementCreateInput i, CancellationToken ct)
    {
        var errors = new FieldErrors();
        await CheckLeaveTypeAsync(errors, i.LeaveTypeId, ct);
        if (i.Entitlement == null || i.Entitlement < 0)
        {
            errors.Add("entitlement", "Should be zero or a positive number");
        }
        var from = ParseDate(errors, "fromDate", i.FromDate);
        var to = ParseDate(errors, "toDate", i.ToDate);
        if (from != null && to != null && from >= to)
        {
            errors.Add("fromDate", "Should be before the to date");
        }
        if (i.BulkAssign == true)
        {
            if (i.LocationId is <= 0)
            {
                errors.Add("locationId", "Should be a positive number");
            }
            if (i.SubunitId is <= 0)
            {
                errors.Add("subunitId", "Should be a positive number");
            }
        }
        else if (i.EmpNumber == null)
        {
            errors.Add("empNumber", "Required");
        }
        errors.ThrowIfAny();
        if (i.BulkAssign != true)
        {
            await _access.RequireAccessibleAsync(actor, i.EmpNumber!.Value, "empNumber", ct);
        }
        return (from!.Value, to!.Value, i.Entitlement!.Value);
    }

    public async Task<LeaveEntitlementView> UpdateAsync(Actor actor, int id, string? fromDate, string? toDate, decimal? entitlement, CancellationToken ct = default)
    {
        var errors = new FieldErrors();
        if (entitlement == null || entitlement < 0)
        {
            errors.Add("entitlement", "Should be zero or a positive number");
        }
        var from = ParseDate(errors, "fromDate", fromDate);
        var to = ParseDate(errors, "toDate", toDate);
        if (from != null && to != null && from >= to)
        {
            errors.Add("fromDate", "Should be before the to date");
        }
        errors.ThrowIfAny();
        var e = await _service.GetAsync(id, ct) ?? throw new NotFoundApiException();
        await CheckAccessibleEntitlementAsync(actor, e, ct);
        e.FromDate = from!.Value;
        e.ToDate = to!.Value;
        e.NoOfDays = entitlement!.Value;
        await _service.SaveAsync(e, ct);
        return ToView((await _service.GetAsync(id, ct))!);
    }

    public async Task<IReadOnlyList<int>> DeleteAsync(Actor actor, IReadOnlyList<int> ids, CancellationToken ct = default)
    {
        var existing = await _service.GetExistingIdsAsync(ids, ct);
        if (existing.Count == 0)
        {
            throw new NotFoundApiException();
        }
        var wanted = existing.Select(i => (uint)i).ToList();
        var rows = await _db.LeaveEntitlements.AsNoTracking().Where(e => wanted.Contains(e.Id)).ToListAsync(ct);
        foreach (var row in rows)
        {
            await CheckAccessibleEntitlementAsync(actor, row, ct);
        }
        var deletable = await _service.GetDeletableIdsAsync(existing, ct);
        if (existing.Except(deletable).Any())
        {
            throw new BadRequestApiException("Bad Request");
        }
        await _service.DeleteAsync(existing, ct);
        return existing;
    }

    // ---- ValidationLeaveEntitlementValueAPI ----------------------------------------------------------------------------

    public async Task<EntitlementValidation> ValidateEntitlementAsync(Actor actor, int id, decimal? entitlement, CancellationToken ct = default)
    {
        if (entitlement == null || entitlement < 0)
        {
            throw new InvalidParamApiException("entitlement", "Should be zero or a positive number");
        }
        var e = await _service.GetAsync(id, ct) ?? throw new NotFoundApiException();
        await CheckAccessibleEntitlementAsync(actor, e, ct);
        return new EntitlementValidation(!(e.DaysUsed > entitlement), (double)e.DaysUsed);
    }

    // ---- EmployeeLeaveEntitlementAPI -----------------------------------------------------------------------------------

    private async Task<(DateTime From, DateTime To)> CommonRangeAsync(FieldErrors errors, int? leaveTypeId, string? fromDate, string? toDate, decimal? entitlement, CancellationToken ct)
    {
        await CheckLeaveTypeAsync(errors, leaveTypeId, ct);
        if (entitlement < 0)
        {
            errors.Add("entitlement", "Should be zero or a positive number");
        }
        DateTime? from = null, to = null;
        if (fromDate != null || toDate != null)
        {
            from = ParseDate(errors, "fromDate", fromDate);
            to = ParseDate(errors, "toDate", toDate);
            if (from != null && to != null && from >= to)
            {
                errors.Add("fromDate", "Should be before the to date");
            }
        }
        errors.ThrowIfAny();
        if (from == null || to == null)
        {
            var (f, t) = await DefaultRangeAsync(ct);
            return (from ?? f, to ?? t);
        }
        return (from.Value, to.Value);
    }

    /// <summary>GET /employees/{empNumber}/leave-entitlements: the "add" entitlement with exactly these dates (0 when none) and what it becomes with the given days.</summary>
    public async Task<EmployeeEntitlementView> GetEmployeeEntitlementAsync(Actor actor, int empNumber, int? leaveTypeId, string? fromDate, string? toDate, decimal? entitlement, CancellationToken ct = default)
    {
        var errors = new FieldErrors();
        var (from, to) = await CommonRangeAsync(errors, leaveTypeId, fromDate, toDate, entitlement, ct);
        await _access.RequireAccessibleAsync(actor, empNumber, "empNumber", ct);
        var employee = await _employees.GetBasicAsync(empNumber, ct) ?? throw new NotFoundApiException();
        var matches = await _service.GetMatchingEntitlementsAsync(empNumber, from, to, leaveTypeId, ct);
        var current = matches.FirstOrDefault(m => m.EntitlementType == EntitlementTypes.Add)?.NoOfDays ?? 0m;
        return ToEmployeeView(employee, current, entitlement ?? 0m);
    }

    private static EmployeeEntitlementView ToEmployeeView(EmployeeBasic e, decimal current, decimal entitlement)
    {
        return new EmployeeEntitlementView(e.EmpNumber, e.LastName, e.FirstName, e.MiddleName, e.EmployeeId, e.TerminationId, new EntitlementAmount((double)current, (double)(current + entitlement)));
    }

    /// <summary>GET /employees/leave-entitlements: the matching employees (subunit/location filter, paged) with the entitlement they have inside the range.</summary>
    public async Task<PagedResult<EmployeeEntitlementView>> ListEmployeeEntitlementsAsync(
        ListQuery q, int? leaveTypeId, string? fromDate, string? toDate, decimal? entitlement, int? locationId, int? subunitId, CancellationToken ct = default)
    {
        var errors = new FieldErrors();
        if (locationId is <= 0)
        {
            errors.Add("locationId", "Should be a positive number");
        }
        if (subunitId is <= 0)
        {
            errors.Add("subunitId", "Should be a positive number");
        }
        var (from, to) = await CommonRangeAsync(errors, leaveTypeId, fromDate, toDate, entitlement, ct);
        var page = await _employees.ListFilteredAsync(q, subunitId, locationId, ct);
        var numbers = page.Items.Select(e => e.EmpNumber).ToList();
        var search = new EntitlementSearch(null, numbers, leaveTypeId, from, to, null);
        var entitlements = (await _service.SearchAsync(search, ListQuery.Parse("0", "0", null, null, LeaveEntitlementService.SortFields, "entitlement.fromDate", allowUnlimited: true), ct)).Items;
        var byEmployee = new Dictionary<int, LeaveEntitlement>();
        foreach (var e in entitlements)
        {
            if (!byEmployee.TryAdd(e.EmpNumber, e))
            {
                throw new InvalidOperationException("Shouldn't get multiple entitlements under same employee for particular leave type");
            }
        }
        var items = page.Items.Select(e => ToEmployeeView(e, byEmployee.TryGetValue(e.EmpNumber, out var found) ? found.NoOfDays : 0m, entitlement ?? 0m)).ToList();
        return new PagedResult<EmployeeEntitlementView>(items, page.Total);
    }
}
