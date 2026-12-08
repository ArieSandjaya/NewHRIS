using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Ohrm.Core.Api;
using Ohrm.Core.Authorization;
using Ohrm.Core.Pim;
using Ohrm.Domain;

namespace Ohrm.Core.Leave;

/// <summary>A duration as sent in the request body: <c>{ "type": "specify_time", "fromTime": "10:00", "toTime": "12:30" }</c>.</summary>
public sealed record DurationInput(string? Type, string? FromTime, string? ToTime);

public sealed record LeaveRequestInput(
    int? LeaveTypeId, string? FromDate, string? ToDate, string? Comment, DurationInput? Duration, DurationInput? EndDuration, string? PartialOption);

/// <summary>The parameter rules of LeaveRequestParamHelperTrait as pure functions, and the building of the <see cref="LeaveParameter"/>.</summary>
public static class LeaveRequestParams
{
    public const int CommentMax = 255;
    private static readonly Regex TimePattern = new(@"^(\d{1,2}):(\d{2})(?::(\d{2}))?$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly string[] PartialOptions = { LeaveParameter.PartialNone, LeaveParameter.PartialAll, LeaveParameter.PartialStart, LeaveParameter.PartialEnd, LeaveParameter.PartialStartEnd };

    /// <summary>A time of day (new DateTime("H:i[:s]") in the original): hours 0-23, minutes and seconds 0-59.</summary>
    public static bool TryParseTime(string? text, out TimeSpan time)
    {
        time = default;
        var m = text == null ? null : TimePattern.Match(text);
        if (m == null || !m.Success)
        {
            return false;
        }
        var h = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
        var min = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
        var sec = m.Groups[3].Success ? int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture) : 0;
        if (h > 23 || min > 59 || sec > 59)
        {
            return false;
        }
        time = new TimeSpan(h, min, sec);
        return true;
    }

    private static LeaveDuration? ToDuration(DurationInput? d)
    {
        if (d?.Type == null)
        {
            return null;
        }
        TimeSpan? from = TryParseTime(d.FromTime, out var f) ? f : null;
        TimeSpan? to = TryParseTime(d.ToTime, out var t) ? t : null;
        return new LeaveDuration(d.Type, from, to);
    }

    private static bool SpecifyTimeOk(DurationInput d)
    {
        return TryParseTime(d.FromTime, out var from) && TryParseTime(d.ToTime, out var to) && from < to;
    }

    /// <summary>Validates the common rules; returns the field errors (empty when valid). The dates must already be parsed.</summary>
    public static Dictionary<string, string[]> Validate(LeaveRequestInput i, DateTime? from, DateTime? to)
    {
        var errors = new Dictionary<string, string[]>();
        void Add(string field, string message) => errors[field] = new[] { message };

        if (from != null && to != null && from > to)
        {
            Add("fromDate", "Should be less than or equal to the to date");
        }
        if (i.Comment != null && i.Comment.Length > CommentMax)
        {
            Add("comment", "Should not exceed " + CommentMax + " characters");
        }
        var sameDay = from != null && to != null && from == to;
        var multiDay = from != null && to != null && from < to;

        // partialOption
        if ((sameDay && i.PartialOption != null) || (i.PartialOption != null && !PartialOptions.Contains(i.PartialOption)))
        {
            Add("partialOption", "Invalid");
        }

        // duration
        var duration = i.Duration;
        var durationNotRequired = (sameDay && duration == null) || (multiDay && (i.PartialOption == null || i.PartialOption == LeaveParameter.PartialNone));
        if (!durationNotRequired)
        {
            var ok = duration?.Type != null && LeaveDuration.DurationMap.Values.Contains(duration.Type);
            if (ok && i.PartialOption != null && duration!.Type == LeaveDuration.FullDay)
            {
                ok = false;
            }
            if (ok && duration!.Type == LeaveDuration.SpecifyTime && !SpecifyTimeOk(duration))
            {
                ok = false;
            }
            if (!ok)
            {
                Add("duration", "Invalid");
            }
        }

        // endDuration
        var end = i.EndDuration;
        if (!(multiDay && i.PartialOption == LeaveParameter.PartialStartEnd))
        {
            if (end != null)
            {
                Add("endDuration", "Invalid");
            }
        }
        else
        {
            var ok = end?.Type is LeaveDuration.HalfDayMorning or LeaveDuration.HalfDayAfternoon or LeaveDuration.SpecifyTime;
            if (ok && end!.Type == LeaveDuration.SpecifyTime && !SpecifyTimeOk(end))
            {
                ok = false;
            }
            if (!ok)
            {
                Add("endDuration", "Invalid");
            }
        }
        return errors;
    }

    /// <summary>getLeaveRequestParams / setMultiDayPartialOptions / setSingleDayDuration.</summary>
    public static LeaveParameter Build(int empNumber, LeaveRequestInput i, DateTime from, DateTime to)
    {
        var typeId = i.LeaveTypeId ?? 0;
        if (from == to)
        {
            var single = ToDuration(i.Duration) ?? new LeaveDuration(LeaveDuration.FullDay);
            return new LeaveParameter(empNumber, typeId, from, to, i.Comment, single, LeaveParameter.PartialNone, null, null);
        }
        var option = i.PartialOption ?? LeaveParameter.PartialNone;
        LeaveDuration? start = null, endDuration = null;
        if (option == LeaveParameter.PartialEnd)
        {
            endDuration = ToDuration(i.Duration);
        }
        else if (option != LeaveParameter.PartialNone)
        {
            start = ToDuration(i.Duration);
        }
        if (option == LeaveParameter.PartialStartEnd)
        {
            endDuration = ToDuration(i.EndDuration);
        }
        return new LeaveParameter(empNumber, typeId, from, to, i.Comment, null, option, start, endDuration);
    }
}

public sealed record RequestListFilter(
    int? EmpNumber, string? IncludeEmployees, IReadOnlyList<int>? Statuses, int? SubunitId, int? LeaveTypeId, string? FromDate, string? ToDate);

// ------------------------------------------------------------------------------------------------------------------------
// The leave request endpoints (MyLeaveRequestAPI = the signed-in employee, EmployeeLeaveRequestAPI = employees the user can reach),
// following OrangeHRM 5.9.1. The list defaults differ: "my" requests include past employees and all five statuses, the employee list
// shows current employees with pending approval requests. Models: default (LeaveRequestModel) or detailed.
// ------------------------------------------------------------------------------------------------------------------------
public sealed class LeaveRequestEndpointService
{
    public static readonly string[] Models = { "default", "detailed" };

    private readonly OhrmDbContext _db;
    private readonly LeaveRequestService _requests;
    private readonly LeaveAllocationService _allocation;
    private readonly EmployeeAccessService _access;

    public LeaveRequestEndpointService(OhrmDbContext db, LeaveRequestService requests, LeaveAllocationService allocation, EmployeeAccessService access)
    {
        _db = db;
        _requests = requests;
        _allocation = allocation;
        _access = access;
    }

    // ---- list ----------------------------------------------------------------------------------------------------------

    public async Task<(PagedResult<LeaveRequestDetailedView> Page, int? EmpNumber)> ListAsync(Actor actor, ListQuery q, RequestListFilter f, bool mine, CancellationToken ct = default)
    {
        var errors = new Dictionary<string, string[]>();
        if (f.IncludeEmployees != null && !EmployeeRules.IncludeModes.Contains(f.IncludeEmployees))
        {
            errors["includeEmployees"] = new[] { "Should be one of: " + string.Join(", ", EmployeeRules.IncludeModes) };
        }
        if (f.Statuses != null && f.Statuses.Any(s => !LeaveRequestService.AllStatuses.Contains(s)))
        {
            errors["statuses"] = new[] { "Should be one of: " + string.Join(", ", LeaveRequestService.AllStatuses) };
        }
        DateTime? from = null, to = null;
        if (f.FromDate != null || f.ToDate != null)
        {
            if (f.FromDate == null || !EmployeeRules.TryParseDate(f.FromDate, out var fd))
            {
                errors["fromDate"] = new[] { f.FromDate == null ? "Required" : "Should be a date in yyyy-MM-dd format" };
            }
            else
            {
                from = fd;
            }
            if (f.ToDate == null || !EmployeeRules.TryParseDate(f.ToDate, out var td))
            {
                errors["toDate"] = new[] { f.ToDate == null ? "Required" : "Should be a date in yyyy-MM-dd format" };
            }
            else
            {
                to = td;
            }
            if (from != null && to != null && from > to)
            {
                errors["fromDate"] = new[] { "Should be less than or equal to the to date" };
            }
        }
        if (f.SubunitId != null && !await _db.Subunits.AnyAsync(s => s.Id == f.SubunitId, ct))
        {
            errors["subunitId"] = new[] { "Invalid" };
        }
        if (f.LeaveTypeId != null && (f.LeaveTypeId <= 0 || !await _db.LeaveTypes.AnyAsync(t => t.Id == (uint)f.LeaveTypeId.Value, ct)))
        {
            errors["leaveTypeId"] = new[] { "Invalid" };
        }
        if (errors.Count > 0)
        {
            throw new InvalidParamApiException(errors);
        }

        int? emp;
        IReadOnlyList<int>? numbers = null;
        if (mine)
        {
            emp = actor.OwnEmpNumber;
        }
        else
        {
            emp = f.EmpNumber;
            if (emp != null)
            {
                await _access.RequireAccessibleAsync(actor, emp.Value, "empNumber", ct);
            }
            else
            {
                var scope = await _access.GetScopeAsync(actor, ct);
                numbers = scope.All ? null : scope.EmpNumbers.ToList();
            }
        }
        var search = new LeaveRequestSearch(
            emp, numbers, from, to, f.Statuses ?? (mine ? LeaveRequestService.AllStatuses : new[] { LeaveStatuses.PendingApproval }),
            f.SubunitId, f.LeaveTypeId, f.IncludeEmployees ?? (mine ? "currentAndPast" : "onlyCurrent"));
        return (await _requests.SearchAsync(actor, search, q, ct), mine ? emp : null);
    }

    // ---- one -----------------------------------------------------------------------------------------------------------

    private async Task<Domain.Entities.LeaveRequest> LoadAsync(Actor actor, int id, bool mine, CancellationToken ct)
    {
        var request = await _requests.GetRequestAsync(id, ct) ?? throw new NotFoundApiException();
        await _requests.CheckAccessibleAsync(actor, request, mine, ct);
        return request;
    }

    public async Task<object> GetOneAsync(Actor actor, int id, string model, bool mine, CancellationToken ct = default)
    {
        var request = await LoadAsync(actor, id, mine, ct);
        return model == "detailed" ? await _requests.GetDetailedAsync(actor, id, ct) : LeaveRequestService.ToView(request);
    }

    public async Task<object> UpdateAsync(Actor actor, int id, string? action, string model, bool mine, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(action))
        {
            throw new InvalidParamApiException("action", "Required");
        }
        var request = await LoadAsync(actor, id, mine, ct);
        await _requests.ChangeStatusAsync(actor, request, action, ct);
        return model == "detailed" ? await _requests.GetDetailedAsync(actor, id, ct) : LeaveRequestService.ToView((await _requests.GetRequestAsync(id, ct))!);
    }

    // ---- apply / assign ------------------------------------------------------------------------------------------------

    private async Task<(LeaveParameter Parameter, int EmpNumber)> ValidateAsync(Actor actor, LeaveRequestInput i, int empNumber, CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();
        DateTime? from = null, to = null;
        if (i.FromDate == null || !EmployeeRules.TryParseDate(i.FromDate, out var f))
        {
            errors["fromDate"] = new[] { i.FromDate == null ? "Required" : "Should be a date in yyyy-MM-dd format" };
        }
        else
        {
            from = f;
        }
        if (i.ToDate == null || !EmployeeRules.TryParseDate(i.ToDate, out var t))
        {
            errors["toDate"] = new[] { i.ToDate == null ? "Required" : "Should be a date in yyyy-MM-dd format" };
        }
        else
        {
            to = t;
        }
        if (i.LeaveTypeId is null or <= 0)
        {
            errors["leaveTypeId"] = new[] { i.LeaveTypeId == null ? "Required" : "Should be a positive number" };
        }
        else if (!await _db.LeaveTypes.AnyAsync(x => x.Id == (uint)i.LeaveTypeId.Value, ct))
        {
            errors["leaveTypeId"] = new[] { "Invalid" };
        }
        foreach (var (k, v) in LeaveRequestParams.Validate(i, from, to))
        {
            errors[k] = v;
        }
        if (errors.Count > 0)
        {
            throw new InvalidParamApiException(errors);
        }
        return (LeaveRequestParams.Build(empNumber, i, from!.Value, to!.Value), empNumber);
    }

    private async Task<object> ResultAsync(Actor actor, LeaveAllocationResult result, string model, CancellationToken ct)
    {
        return model == "detailed"
            ? await _requests.GetDetailedAsync(actor, (int)result.Request.Id, ct)
            : LeaveRequestService.ToView((await _requests.GetRequestAsync((int)result.Request.Id, ct))!);
    }

    public async Task<object> ApplyAsync(Actor actor, LeaveRequestInput i, string model, CancellationToken ct = default)
    {
        var own = actor.OwnEmpNumber ?? throw new InvalidOperationException("The user has no employee record.");
        var (parameter, _) = await ValidateAsync(actor, i, own, ct);
        try
        {
            return await ResultAsync(actor, await _allocation.ApplyAsync(actor, parameter, ct), model, ct);
        }
        catch (LeaveAllocationException e)
        {
            throw new BadRequestApiException(e.Message);
        }
    }

    public async Task<object> AssignAsync(Actor actor, int? empNumber, LeaveRequestInput i, string model, CancellationToken ct = default)
    {
        if (empNumber is null or <= 0)
        {
            throw new InvalidParamApiException("empNumber", "Required");
        }
        await _access.RequireAccessibleAsync(actor, empNumber.Value, "empNumber", ct);
        var (parameter, _) = await ValidateAsync(actor, i, empNumber.Value, ct);
        try
        {
            return await ResultAsync(actor, await _allocation.AssignAsync(actor, parameter, ct), model, ct);
        }
        catch (LeaveAllocationException e)
        {
            throw new BadRequestApiException(e.Message);
        }
    }
}
