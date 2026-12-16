using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Ohrm.Core.Api;
using Ohrm.Core.Authorization;
using Ohrm.Core.Pim;
using Ohrm.Domain;
using Ohrm.Domain.Entities;

namespace Ohrm.Core.Leave;

public sealed record ReportColumn(string Name, string Prop, int? Size, string? Pin, IReadOnlyDictionary<string, object>? CellProperties);

public sealed record ReportDefinition(IReadOnlyList<ReportColumn> Headers);

public sealed record ReportDataResult(IReadOnlyList<Dictionary<string, object?>> Rows, Dictionary<string, object?> Meta);

/// <summary>Pure parts of the leave reports.</summary>
public static class LeaveReportRules
{
    public const string EmployeeReport = "employee_leave_entitlements_and_usage";
    public const string MyReport = "my_leave_entitlements_and_usage";
    public const string LeaveTypeReport = "leave_type_leave_entitlements_and_usage";
    public const int ColumnSize = 150;

    public static readonly IReadOnlyCollection<string> TypeSortFields = new[] { "leaveType.name" };

    public static readonly IReadOnlyCollection<string> EmployeeSortFields = new[]
    {
        "employee.lastName", "employee.firstName", "employee.middleName", "employee.empNumber", "employee.employeeId",
    };

    /// <summary>numberFormatWithGroupedThousands($n, 2): PHP number_format with a "," thousands separator and "." decimals (rounding half away from zero).</summary>
    public static string Days(double value)
    {
        var rounded = Math.Round((decimal)value, 2, MidpointRounding.AwayFromZero);
        return rounded.ToString("#,##0.00", CultureInfo.InvariantCulture);
    }

    private static IReadOnlyDictionary<string, object> Cell(bool alt, bool action)
    {
        var classes = new Dictionary<string, object>();
        if (alt)
        {
            classes["col-alt"] = true;
        }
        if (action)
        {
            classes["cell-action"] = true;
        }
        return new Dictionary<string, object> { ["class"] = classes };
    }

    private static List<ReportColumn> DayColumns() => new()
    {
        new ReportColumn("Leave Entitlements (Days)", "entitlementDays", ColumnSize, null, Cell(true, true)),
        new ReportColumn("Leave Pending Approval (Days)", "pendingApprovalDays", ColumnSize, null, Cell(false, true)),
        new ReportColumn("Leave Scheduled (Days)", "scheduledDays", ColumnSize, null, Cell(false, true)),
        new ReportColumn("Leave Taken (Days)", "takenDays", ColumnSize, null, Cell(false, true)),
        new ReportColumn("Leave Balance (Days)", "balanceDays", ColumnSize, null, Cell(true, false)),
    };

    /// <summary>getHeaderDefinition of the three reports; null for an unknown report name.</summary>
    public static ReportDefinition? Definition(string name)
    {
        switch (name)
        {
            case EmployeeReport:
            case MyReport:
                return new ReportDefinition(new[] { new ReportColumn("Leave Type", "leaveTypeName", ColumnSize, "colPinStart", null) }.Concat(DayColumns()).ToList());
            case LeaveTypeReport:
                return new ReportDefinition(new[] { new ReportColumn("Employee", "employeeName", ColumnSize, "colPinStart", null) }.Concat(DayColumns()).ToList());
            default:
                return null;
        }
    }

    public static string EmployeeName(string first, string last, bool past) => first + " " + last + (past ? " (Past Employee)" : string.Empty);

    /// <summary>The links of the cells (the "_url" of a row); <paramref name="my"/> picks the "my" screens.</summary>
    public static Dictionary<string, string> Urls(bool my, bool employeeReport, int empNumber, DateTime from, DateTime to, int leaveTypeId)
    {
        var entitlements = employeeReport && my ? "/leave/viewMyLeaveEntitlements" : "/leave/viewLeaveEntitlements";
        var list = employeeReport && my ? "/leave/viewMyLeaveList" : "/leave/viewLeaveList";
        var f = from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var t = to.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var common = $"?empNumber={empNumber}&fromDate={f}&toDate={t}&leaveTypeId={leaveTypeId}";
        return new Dictionary<string, string>
        {
            ["entitlementDays"] = entitlements + common,
            ["pendingApprovalDays"] = list + common + "&status=" + LeaveStatuses.PendingApproval,
            ["scheduledDays"] = list + common + "&status=" + LeaveStatuses.Approved,
            ["takenDays"] = list + common + "&status=" + LeaveStatuses.Taken,
        };
    }
}

// ------------------------------------------------------------------------------------------------------------------------
// The three leave reports of OrangeHRM 5.9.1 (LeaveReportAPI / LeaveReportDataAPI with EmployeeLeaveEntitlementUsageReport,
// MyLeaveEntitlementUsageReport and LeaveTypeLeaveEntitlementUsageReport). Access: the report's data group needs read for the user's roles
// (403), and the employee and "my" reports need a defined leave period (400). All figures are the balance of the leave type for the
// period (default: the current leave period), formatted with two decimals.
// ------------------------------------------------------------------------------------------------------------------------
public sealed class LeaveReportService
{
    private readonly OhrmDbContext _db;
    private readonly PermissionService _permissions;
    private readonly LeaveConfigurationService _config;
    private readonly LeavePeriodService _periods;
    private readonly LeaveEntitlementService _entitlements;
    private readonly EmployeeAccessService _access;

    public LeaveReportService(
        OhrmDbContext db, PermissionService permissions, LeaveConfigurationService config, LeavePeriodService periods,
        LeaveEntitlementService entitlements, EmployeeAccessService access)
    {
        _db = db;
        _permissions = permissions;
        _config = config;
        _periods = periods;
        _entitlements = entitlements;
        _access = access;
    }

    private static string Ymd(DateTime d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private async Task CheckAccessAsync(Actor actor, string name, CancellationToken ct)
    {
        var dataGroup = name switch
        {
            LeaveReportRules.EmployeeReport => "leave_report_employee_leave_entitlements_and_usage",
            LeaveReportRules.MyReport => "leave_report_my_leave_entitlements_and_usage",
            _ => "leave_report_leave_type_leave_entitlements_and_usage",
        };
        if (!(await _permissions.GetDataGroupPermissionsAsync(dataGroup, actor.Roles, false, ct)).CanRead)
        {
            throw new ForbiddenApiException();
        }
        if (name != LeaveReportRules.LeaveTypeReport && !await _config.IsLeavePeriodDefinedAsync(ct))
        {
            throw new BadRequestApiException("Leave period is not defined");
        }
    }

    /// <summary>GET /reports: the column definitions (and an empty filter list).</summary>
    public async Task<ReportDefinition> GetDefinitionAsync(Actor actor, string? name, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(name))
        {
            throw new InvalidParamApiException("name", "Required");
        }
        var definition = LeaveReportRules.Definition(name) ?? throw new BadRequestApiException("Invalid report name");
        await CheckAccessAsync(actor, name, ct);
        return definition;
    }

    private async Task<(DateTime From, DateTime To)> RangeAsync(string? fromDate, string? toDate, CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();
        DateTime? from = null, to = null;
        if (fromDate != null)
        {
            if (EmployeeRules.TryParseDate(fromDate, out var f))
            {
                from = f;
            }
            else
            {
                errors["fromDate"] = new[] { "Should be a date in yyyy-MM-dd format" };
            }
        }
        if (toDate != null)
        {
            if (EmployeeRules.TryParseDate(toDate, out var t))
            {
                to = t;
            }
            else
            {
                errors["toDate"] = new[] { "Should be a date in yyyy-MM-dd format" };
            }
        }
        if (errors.Count > 0)
        {
            throw new InvalidParamApiException(errors);
        }
        if (from == null || to == null)
        {
            var current = await _periods.GetCurrentLeavePeriodAsync(ct) ?? throw new BadRequestApiException("Leave Period Start Date Is Not Defined.");
            from ??= current.StartDate;
            to ??= current.EndDate;
        }
        return (from.Value, to.Value);
    }

    private static Dictionary<string, object?> Row(string primaryProp, string primary, LeaveBalanceResult b)
    {
        return new Dictionary<string, object?>
        {
            [primaryProp] = primary,
            ["entitlementDays"] = LeaveReportRules.Days((double)b.Entitled),
            ["pendingApprovalDays"] = LeaveReportRules.Days((double)b.Pending),
            ["scheduledDays"] = LeaveReportRules.Days((double)b.Scheduled),
            ["takenDays"] = LeaveReportRules.Days((double)b.Taken),
            ["balanceDays"] = LeaveReportRules.Days((double)b.Balance),
        };
    }

    /// <summary>GET /reports/data for the employee and "my" reports: one row per leave type the employee can have.</summary>
    public async Task<ReportDataResult> EmployeeDataAsync(Actor actor, string name, int? empNumber, string? fromDate, string? toDate, ListQuery q, CancellationToken ct = default)
    {
        await CheckAccessAsync(actor, name, ct);
        var my = name == LeaveReportRules.MyReport;
        if (!my && empNumber == null)
        {
            throw new InvalidParamApiException("empNumber", "Required");
        }
        if (!my && empNumber != null)
        {
            await _access.RequireAccessibleAsync(actor, empNumber.Value, "empNumber", ct);
        }
        // The "my" report always belongs to the signed-in employee.
        var emp = my ? actor.OwnEmpNumber ?? throw new InvalidOperationException("The user has no employee record.") : empNumber!.Value;
        var (from, to) = await RangeAsync(fromDate, toDate, ct);

        var query = _db.LeaveTypes.AsNoTracking().Where(t =>
            (t.Situational && _db.LeaveEntitlements.Any(e => e.EmpNumber == emp && e.LeaveTypeId == t.Id
                && ((e.FromDate <= from && e.ToDate >= from) || (e.FromDate <= to && e.ToDate >= to) || (e.FromDate >= from && e.ToDate <= to))))
            || !t.Situational);
        var total = await query.CountAsync(ct);
        var ordered = q.Descending ? query.OrderByDescending(t => t.Name) : query.OrderBy(t => t.Name);
        var paged = ordered.ThenBy(t => t.Id).Skip(q.Offset);
        if (!q.Unlimited)
        {
            paged = paged.Take(q.Limit);
        }
        var rows = new List<Dictionary<string, object?>>();
        foreach (var type in await paged.ToListAsync(ct))
        {
            var balance = await _entitlements.GetLeaveBalanceAsync(emp, (int)type.Id, from, to, ct);
            var row = Row("leaveTypeName", type.Name + (type.Deleted ? " (Deleted)" : string.Empty), balance);
            row["leaveTypeDeleted"] = type.Deleted;
            row["_url"] = LeaveReportRules.Urls(my, true, emp, from, to, (int)type.Id);
            rows.Add(row);
        }
        var e = await _db.Employees.AsNoTracking().FirstOrDefaultAsync(x => x.EmpNumber == emp, ct);
        var meta = new Dictionary<string, object?>
        {
            ["total"] = total,
            ["employee"] = e == null ? null : new LeaveRequestEmployeeView(e.EmpNumber, e.LastName, e.FirstName, e.MiddleName, e.EmployeeId, e.TerminationId),
        };
        return new ReportDataResult(rows, meta);
    }

    /// <summary>GET /reports/data for the leave type report: one row per accessible employee.</summary>
    public async Task<ReportDataResult> LeaveTypeDataAsync(
        Actor actor, int? leaveTypeId, int? jobTitleId, int? subunitId, int? locationId, string? includeEmployees, string? fromDate, string? toDate, ListQuery q, CancellationToken ct = default)
    {
        await CheckAccessAsync(actor, LeaveReportRules.LeaveTypeReport, ct);
        var errors = new Dictionary<string, string[]>();
        if (leaveTypeId == null)
        {
            errors["leaveTypeId"] = new[] { "Required" };
        }
        else if (!await _db.LeaveTypes.AnyAsync(t => t.Id == (uint)leaveTypeId.Value, ct))
        {
            errors["leaveTypeId"] = new[] { "Invalid" };
        }
        if (jobTitleId != null && !await _db.JobTitles.AnyAsync(j => j.Id == jobTitleId, ct))
        {
            errors["jobTitleId"] = new[] { "Invalid" };
        }
        if (locationId != null && !await _db.Locations.AnyAsync(l => l.Id == locationId, ct))
        {
            errors["locationId"] = new[] { "Invalid" };
        }
        if (subunitId != null && !await _db.Subunits.AnyAsync(s => s.Id == subunitId, ct))
        {
            errors["subunitId"] = new[] { "Invalid" };
        }
        if (includeEmployees != null && !EmployeeRules.IncludeModes.Contains(includeEmployees))
        {
            errors["includeEmployees"] = new[] { "Should be one of: " + string.Join(", ", EmployeeRules.IncludeModes) };
        }
        if (errors.Count > 0)
        {
            throw new InvalidParamApiException(errors);
        }
        var (from, to) = await RangeAsync(fromDate, toDate, ct);

        IQueryable<Employee> query = _db.Employees.AsNoTracking().Where(e => e.PurgedAt == null);
        var mode = includeEmployees ?? "onlyCurrent";
        if (mode == "onlyCurrent")
        {
            query = query.Where(e => e.TerminationId == null);
        }
        else if (mode == "onlyPast")
        {
            query = query.Where(e => e.TerminationId != null);
        }
        if (subunitId != null)
        {
            var root = await _db.Subunits.AsNoTracking().FirstAsync(s => s.Id == subunitId, ct);
            var lft = root.Lft;
            var rgt = root.Rgt;
            var chain = _db.Subunits.Where(s => s.Lft >= lft && s.Rgt <= rgt).Select(s => (int?)s.Id);
            query = query.Where(e => chain.Contains(e.WorkStation));
        }
        if (locationId != null)
        {
            var loc = locationId.Value;
            query = query.Where(e => _db.EmpLocationses.Any(l => l.EmpNumber == e.EmpNumber && l.LocationId == loc));
        }
        if (jobTitleId != null)
        {
            query = query.Where(e => e.JobTitleCode == jobTitleId);
        }
        var scope = await _access.GetScopeAsync(actor, ct);
        if (!scope.All)
        {
            var numbers = scope.EmpNumbers.ToList();
            query = query.Where(e => numbers.Contains(e.EmpNumber));
        }
        var total = await query.CountAsync(ct);
        IOrderedQueryable<Employee> ordered = q.SortField switch
        {
            "employee.firstName" => q.Descending ? query.OrderByDescending(e => e.FirstName) : query.OrderBy(e => e.FirstName),
            "employee.middleName" => q.Descending ? query.OrderByDescending(e => e.MiddleName) : query.OrderBy(e => e.MiddleName),
            "employee.empNumber" => q.Descending ? query.OrderByDescending(e => e.EmpNumber) : query.OrderBy(e => e.EmpNumber),
            "employee.employeeId" => q.Descending ? query.OrderByDescending(e => e.EmployeeId) : query.OrderBy(e => e.EmployeeId),
            _ => q.Descending ? query.OrderByDescending(e => e.LastName) : query.OrderBy(e => e.LastName),
        };
        var paged = ordered.ThenBy(e => e.EmpNumber).Skip(q.Offset);
        if (!q.Unlimited)
        {
            paged = paged.Take(q.Limit);
        }
        var type = leaveTypeId!.Value;
        var rows = new List<Dictionary<string, object?>>();
        foreach (var e in await paged.ToListAsync(ct))
        {
            var balance = await _entitlements.GetLeaveBalanceAsync(e.EmpNumber, type, from, to, ct);
            var row = Row("employeeName", LeaveReportRules.EmployeeName(e.FirstName, e.LastName, e.TerminationId != null), balance);
            row["terminationId"] = e.TerminationId;
            row["_url"] = LeaveReportRules.Urls(false, false, e.EmpNumber, from, to, type);
            rows.Add(row);
        }
        var t = await _db.LeaveTypes.AsNoTracking().FirstAsync(x => x.Id == (uint)type, ct);
        var meta = new Dictionary<string, object?> { ["total"] = total, ["leaveType"] = new LeaveTypeView((int)t.Id, t.Name, t.Deleted, t.Situational) };
        return new ReportDataResult(rows, meta);
    }
}
