using Microsoft.AspNetCore.Mvc;
using Ohrm.Api.Security;
using Ohrm.Core.Api;
using Ohrm.Core.Leave;

namespace Ohrm.Api.Controllers;

/// <summary>Leave types (LeaveTypeAPI). The /eligible endpoint belongs to the entitlement stage.</summary>
[ApiController]
[Route("api/v2/leave/leave-types")]
[LegacyApi(@"OrangeHRM\Leave\Api\LeaveTypeAPI")]
public sealed class LeaveTypesController : ControllerBase
{
    private readonly LeaveTypeService _service;

    public LeaveTypesController(LeaveTypeService service)
    {
        _service = service;
    }

    public sealed record LeaveTypeRequest(string? Name, bool? Situational);

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? limit, [FromQuery] string? offset, [FromQuery] string? sortField, [FromQuery] string? sortOrder, [FromQuery] string? name, CancellationToken ct)
    {
        var q = ListQuery.Parse(limit, offset, sortField, sortOrder, LeaveTypeService.SortFields, "leaveType.name", allowUnlimited: true);
        var page = await _service.ListAsync(q, name, ct);
        return Ok(ApiResponse.List<LeaveTypeView>(page.Items, page.Total));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct) => Ok(ApiResponse.Ok(await _service.GetAsync(id, ct)));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] LeaveTypeRequest r, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.CreateAsync(new LeaveTypeInput(r.Name, r.Situational), ct)));

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] LeaveTypeRequest r, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.UpdateAsync(id, new LeaveTypeInput(r.Name, r.Situational), ct)));

    [HttpDelete]
    public async Task<IActionResult> Delete([FromBody] IdsRequest r, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.DeleteAsync(IdList.Require(r.Ids), ct)));
}

/// <summary>Holidays (HolidayAPI): the list needs fromDate and toDate and expands recurring holidays.</summary>
[ApiController]
[Route("api/v2/leave/holidays")]
[LegacyApi(@"OrangeHRM\Leave\Api\HolidayAPI")]
public sealed class HolidaysController : ControllerBase
{
    private readonly HolidayService _service;

    public HolidaysController(HolidayService service)
    {
        _service = service;
    }

    public sealed record HolidayRequest(string? Name, string? Date, bool? Recurring, int? Length);

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? limit, [FromQuery] string? offset, [FromQuery] string? sortField, [FromQuery] string? sortOrder,
        [FromQuery] string? fromDate, [FromQuery] string? toDate, CancellationToken ct)
    {
        var q = ListQuery.Parse(limit, offset, sortField, sortOrder, HolidayService.SortFields, "holiday.date", allowUnlimited: true);
        var page = await _service.ListAsync(q, fromDate, toDate, ct);
        return Ok(ApiResponse.List<HolidayView>(page.Items, page.Total));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct) => Ok(ApiResponse.Ok(await _service.GetAsync(id, ct)));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] HolidayRequest r, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.CreateAsync(new HolidayInput(r.Name, r.Date, r.Recurring, r.Length), ct)));

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] HolidayRequest r, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.UpdateAsync(id, new HolidayInput(r.Name, r.Date, r.Recurring, r.Length), ct)));

    [HttpDelete]
    public async Task<IActionResult> Delete([FromBody] IdsRequest r, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.DeleteAsync(IdList.Require(r.Ids), ct)));
}

/// <summary>The work week (WorkWeekAPI): one record; model=default|indexed.</summary>
[ApiController]
[Route("api/v2/leave/workweek")]
[LegacyApi(@"OrangeHRM\Leave\Api\WorkWeekAPI")]
public sealed class WorkWeekController : ControllerBase
{
    private readonly WorkWeekService _service;

    public WorkWeekController(WorkWeekService service)
    {
        _service = service;
    }

    public sealed record WorkWeekRequest(int? Monday, int? Tuesday, int? Wednesday, int? Thursday, int? Friday, int? Saturday, int? Sunday);

    private static IActionResult Shape(WorkWeekView view, string? model)
        => new OkObjectResult(model == "indexed" ? ApiResponse.Ok(WorkWeekService.ToIndexed(view)) : (object)ApiResponse.Ok(view));

    private static void CheckModel(string? model)
    {
        if (model != null && model != "default" && model != "indexed")
        {
            throw new InvalidParamApiException("model", "Should be one of: default, indexed");
        }
    }

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] string? model, CancellationToken ct)
    {
        CheckModel(model);
        return Shape(await _service.GetAsync(ct), model);
    }

    [HttpPut]
    public async Task<IActionResult> Update([FromQuery] string? model, [FromBody] WorkWeekRequest r, CancellationToken ct)
    {
        CheckModel(model);
        return Shape(await _service.UpdateAsync(new WorkWeekInput(r.Monday, r.Tuesday, r.Wednesday, r.Thursday, r.Friday, r.Saturday, r.Sunday), ct), model);
    }
}

/// <summary>The leave period (LeavePeriodAPI): leave-period (GET, PUT) and leave-periods (GET).</summary>
[ApiController]
[LegacyApi(@"OrangeHRM\Leave\Api\LeavePeriodAPI")]
public sealed class LeavePeriodController : ControllerBase
{
    private readonly LeavePeriodService _service;

    public LeavePeriodController(LeavePeriodService service)
    {
        _service = service;
    }

    public sealed record LeavePeriodRequest(int? StartMonth, int? StartDay);

    private static Dictionary<string, object?> Meta(bool defined, LeavePeriodView? current)
        => new Dictionary<string, object?> { ["leavePeriodDefined"] = defined, ["currentLeavePeriod"] = current };

    [HttpGet("api/v2/leave/leave-period")]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var r = await _service.GetAsync(ct);
        return Ok(ApiResponse.Ok(r.History, Meta(r.LeavePeriodDefined, r.CurrentLeavePeriod)));
    }

    [HttpPut("api/v2/leave/leave-period")]
    public async Task<IActionResult> Update([FromBody] LeavePeriodRequest request, CancellationToken ct)
    {
        var r = await _service.UpdateAsync(new LeavePeriodInput(request.StartMonth, request.StartDay), ct);
        return Ok(ApiResponse.Ok(r.History, Meta(r.LeavePeriodDefined, r.CurrentLeavePeriod)));
    }

    [HttpGet("api/v2/leave/leave-periods")]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var r = await _service.ListAsync(ct);
        return Ok(new ApiEnvelope<IReadOnlyList<LeavePeriodView>>(r.Periods, Meta(r.LeavePeriodDefined, r.CurrentLeavePeriod), new List<object>()));
    }
}

/// <summary>Leave entitlements (LeaveEntitlementAPI, ValidationLeaveEntitlementValueAPI).</summary>
[ApiController]
[Route("api/v2/leave/leave-entitlements")]
public sealed class LeaveEntitlementsController : ControllerBase
{
    private const string Api = @"OrangeHRM\Leave\Api\LeaveEntitlementAPI";
    private const string ValidationApi = @"OrangeHRM\Leave\Api\ValidationLeaveEntitlementValueAPI";

    private readonly LeaveEntitlementEndpointService _service;
    private readonly CurrentUser _current;

    public LeaveEntitlementsController(LeaveEntitlementEndpointService service, CurrentUser current)
    {
        _service = service;
        _current = current;
    }

    public sealed record EntitlementCreateRequest(
        bool? BulkAssign, int? LeaveTypeId, string? FromDate, string? ToDate, System.Text.Json.JsonElement? Entitlement, int? EmpNumber, int? LocationId, int? SubunitId);

    public sealed record EntitlementUpdateRequest(string? FromDate, string? ToDate, System.Text.Json.JsonElement? Entitlement);

    internal static decimal? Number(System.Text.Json.JsonElement? value)
    {
        if (value is not { } v)
        {
            return null;
        }
        return v.ValueKind switch
        {
            System.Text.Json.JsonValueKind.Number => v.GetDecimal(),
            System.Text.Json.JsonValueKind.String when decimal.TryParse(v.GetString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d) => d,
            _ => throw new InvalidParamApiException("entitlement", "Should be a number"),
        };
    }

    private static string CheckModel(string? model)
    {
        if (model != null && !LeaveEntitlementEndpointService.Models.Contains(model))
        {
            throw new InvalidParamApiException("model", "Should be one of: " + string.Join(", ", LeaveEntitlementEndpointService.Models));
        }
        return model ?? "default";
    }

    [HttpGet]
    [LegacyApi(Api)]
    public async Task<IActionResult> List(
        [FromQuery] string? limit, [FromQuery] string? offset, [FromQuery] string? sortField, [FromQuery] string? sortOrder,
        [FromQuery] int? empNumber, [FromQuery] int? leaveTypeId, [FromQuery] string? fromDate, [FromQuery] string? toDate,
        [FromQuery] bool? leaveTypeDeleted, [FromQuery] string? model, CancellationToken ct)
    {
        var q = ListQuery.Parse(limit, offset, sortField, sortOrder, LeaveEntitlementService.SortFields, "entitlement.fromDate", allowUnlimited: true);
        var r = await _service.ListAsync(await _current.GetActorAsync(ct), q, empNumber, leaveTypeId, fromDate, toDate, leaveTypeDeleted, CheckModel(model), ct);
        var meta = new Dictionary<string, object?>
        {
            ["total"] = r.Total, ["sum"] = r.Sum, ["fromDate"] = r.FromDate, ["toDate"] = r.ToDate, ["empNumber"] = r.EmpNumber,
        };
        return Ok(new ApiEnvelope<IReadOnlyList<object>>(r.Items, meta, new List<object>()));
    }

    [HttpGet("{id:int}")]
    [LegacyApi(Api)]
    public async Task<IActionResult> Get(int id, [FromQuery] string? model, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.GetOneAsync(await _current.GetActorAsync(ct), id, CheckModel(model), ct)));

    [HttpPost]
    [LegacyApi(Api)]
    public async Task<IActionResult> Create([FromBody] EntitlementCreateRequest r, CancellationToken ct)
    {
        var input = new EntitlementCreateInput(r.BulkAssign, r.LeaveTypeId, r.FromDate, r.ToDate, Number(r.Entitlement), r.EmpNumber, r.LocationId, r.SubunitId);
        var actor = await _current.GetActorAsync(ct);
        if (r.BulkAssign == true)
        {
            var bulk = await _service.BulkCreateAsync(actor, input, ct);
            return Ok(new ApiEnvelope<IReadOnlyList<LeaveEntitlementView>>(bulk.Items, new Dictionary<string, object?> { ["count"] = bulk.Count }, new List<object>()));
        }
        return Ok(ApiResponse.Ok(await _service.CreateAsync(actor, input, ct)));
    }

    [HttpPut("{id:int}")]
    [LegacyApi(Api)]
    public async Task<IActionResult> Update(int id, [FromBody] EntitlementUpdateRequest r, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.UpdateAsync(await _current.GetActorAsync(ct), id, r.FromDate, r.ToDate, Number(r.Entitlement), ct)));

    [HttpDelete]
    [LegacyApi(Api)]
    public async Task<IActionResult> Delete([FromBody] IdsRequest r, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.DeleteAsync(await _current.GetActorAsync(ct), IdList.Require(r.Ids), ct)));

    [HttpGet("{id:int}/validation/entitlements")]
    [LegacyApi(ValidationApi)]
    public async Task<IActionResult> Validate(int id, [FromQuery] string? entitlement, CancellationToken ct)
    {
        decimal? value = null;
        if (entitlement != null)
        {
            if (!decimal.TryParse(entitlement, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d))
            {
                throw new InvalidParamApiException("entitlement", "Should be a number");
            }
            value = d;
        }
        return Ok(ApiResponse.Ok(await _service.ValidateEntitlementAsync(await _current.GetActorAsync(ct), id, value, ct)));
    }
}

/// <summary>Entitlements per employee (EmployeeLeaveEntitlementAPI).</summary>
[ApiController]
[LegacyApi(@"OrangeHRM\Leave\Api\EmployeeLeaveEntitlementAPI")]
public sealed class EmployeeLeaveEntitlementsController : ControllerBase
{
    private readonly LeaveEntitlementEndpointService _service;
    private readonly CurrentUser _current;

    public EmployeeLeaveEntitlementsController(LeaveEntitlementEndpointService service, CurrentUser current)
    {
        _service = service;
        _current = current;
    }

    private static decimal? Parse(string? text)
    {
        if (text == null)
        {
            return null;
        }
        return decimal.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d)
            ? d : throw new InvalidParamApiException("entitlement", "Should be a number");
    }

    [HttpGet("api/v2/leave/employees/{empNumber:int}/leave-entitlements")]
    public async Task<IActionResult> Get(int empNumber, [FromQuery] int? leaveTypeId, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? entitlement, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.GetEmployeeEntitlementAsync(await _current.GetActorAsync(ct), empNumber, leaveTypeId, fromDate, toDate, Parse(entitlement), ct)));

    [HttpGet("api/v2/leave/employees/leave-entitlements")]
    public async Task<IActionResult> List(
        [FromQuery] string? limit, [FromQuery] string? offset, [FromQuery] string? sortField, [FromQuery] string? sortOrder,
        [FromQuery] int? leaveTypeId, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? entitlement,
        [FromQuery] int? locationId, [FromQuery] int? subunitId, CancellationToken ct)
    {
        var q = ListQuery.Parse(limit, offset, sortField, sortOrder, Ohrm.Core.Pim.EmployeeRules.SortFields, "employee.lastName");
        var page = await _service.ListEmployeeEntitlementsAsync(q, leaveTypeId, fromDate, toDate, Parse(entitlement), locationId, subunitId, ct);
        return Ok(ApiResponse.List<EmployeeEntitlementView>(page.Items, page.Total));
    }
}

public sealed record DurationRequest(string? Type, string? FromTime, string? ToTime);

public sealed record LeaveRequestBody(
    int? LeaveTypeId, string? FromDate, string? ToDate, string? Comment, DurationRequest? Duration, DurationRequest? EndDuration, string? PartialOption, int? EmpNumber);

/// <summary>Shared by the two leave request controllers (EmployeeLeaveRequestAPI is the base of MyLeaveRequestAPI in the original).</summary>
public abstract class LeaveRequestControllerBase : ControllerBase
{
    private readonly LeaveRequestEndpointService _service;
    private readonly CurrentUser _current;
    private readonly bool _mine;

    protected LeaveRequestControllerBase(LeaveRequestEndpointService service, CurrentUser current, bool mine)
    {
        _service = service;
        _current = current;
        _mine = mine;
    }

    public sealed record ActionBody(string? Action);

    protected static string CheckModel(string? model)
    {
        if (model != null && !LeaveRequestEndpointService.Models.Contains(model))
        {
            throw new InvalidParamApiException("model", "Should be one of: " + string.Join(", ", LeaveRequestEndpointService.Models));
        }
        return model ?? "default";
    }

    private static LeaveRequestInput ToInput(LeaveRequestBody b) => new LeaveRequestInput(
        b.LeaveTypeId, b.FromDate, b.ToDate, b.Comment,
        b.Duration == null ? null : new DurationInput(b.Duration.Type, b.Duration.FromTime, b.Duration.ToTime),
        b.EndDuration == null ? null : new DurationInput(b.EndDuration.Type, b.EndDuration.FromTime, b.EndDuration.ToTime), b.PartialOption);

    protected async Task<IActionResult> ListCore(
        string? limit, string? offset, string? sortField, string? sortOrder, int? empNumber, string? includeEmployees, int[]? statuses, int[]? statusesBracket,
        int? subunitId, int? leaveTypeId, string? fromDate, string? toDate, CancellationToken ct)
    {
        var q = ListQuery.Parse(limit, offset, sortField, sortOrder, LeaveRequestService.SortFields, "leave.date", defaultDescending: true);
        var all = (statuses ?? Array.Empty<int>()).Concat(statusesBracket ?? Array.Empty<int>()).ToList();
        var filter = new RequestListFilter(empNumber, includeEmployees, all.Count == 0 ? null : all, subunitId, leaveTypeId, fromDate, toDate);
        var (page, emp) = await _service.ListAsync(await _current.GetActorAsync(ct), q, filter, _mine, ct);
        var meta = new Dictionary<string, object?> { ["total"] = page.Total };
        if (_mine)
        {
            meta["empNumber"] = emp;
        }
        return Ok(new ApiEnvelope<IReadOnlyList<LeaveRequestDetailedView>>(page.Items, meta, new List<object>()));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, [FromQuery] string? model, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.GetOneAsync(await _current.GetActorAsync(ct), id, CheckModel(model), _mine, ct)));

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] ActionBody body, [FromQuery] string? model, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.UpdateAsync(await _current.GetActorAsync(ct), id, body.Action, CheckModel(model), _mine, ct)));

    [HttpDelete]
    public IActionResult Delete() => StatusCode(StatusCodes.Status501NotImplemented);

    protected async Task<IActionResult> CreateCore(LeaveRequestBody body, string? model, CancellationToken ct)
    {
        var actor = await _current.GetActorAsync(ct);
        var m = CheckModel(model);
        var input = ToInput(body);
        return Ok(ApiResponse.Ok(_mine ? await _service.ApplyAsync(actor, input, m, ct) : await _service.AssignAsync(actor, body.EmpNumber, input, m, ct)));
    }
}

/// <summary>MyLeaveRequestAPI: the signed-in employee applies for leave and sees their own requests.</summary>
[ApiController]
[Route("api/v2/leave/leave-requests")]
[LegacyApi(@"OrangeHRM\Leave\Api\MyLeaveRequestAPI")]
public sealed class MyLeaveRequestsController : LeaveRequestControllerBase
{
    public MyLeaveRequestsController(LeaveRequestEndpointService service, CurrentUser current) : base(service, current, true) { }

    [HttpGet]
    public Task<IActionResult> List(
        [FromQuery] string? limit, [FromQuery] string? offset, [FromQuery] string? sortField, [FromQuery] string? sortOrder, [FromQuery] string? includeEmployees,
        [FromQuery(Name = "statuses")] int[]? statuses, [FromQuery(Name = "statuses[]")] int[]? statusesBracket, [FromQuery] int? leaveTypeId,
        [FromQuery] string? fromDate, [FromQuery] string? toDate, CancellationToken ct)
        => ListCore(limit, offset, sortField, sortOrder, null, includeEmployees, statuses, statusesBracket, null, leaveTypeId, fromDate, toDate, ct);

    [HttpPost]
    public Task<IActionResult> Create([FromBody] LeaveRequestBody body, [FromQuery] string? model, CancellationToken ct) => CreateCore(body, model, ct);
}

/// <summary>EmployeeLeaveRequestAPI: leave requests of the employees the user can reach, and assigning leave.</summary>
[ApiController]
[Route("api/v2/leave/employees/leave-requests")]
[LegacyApi(@"OrangeHRM\Leave\Api\EmployeeLeaveRequestAPI")]
public sealed class EmployeeLeaveRequestsController : LeaveRequestControllerBase
{
    public EmployeeLeaveRequestsController(LeaveRequestEndpointService service, CurrentUser current) : base(service, current, false) { }

    [HttpGet]
    public Task<IActionResult> List(
        [FromQuery] string? limit, [FromQuery] string? offset, [FromQuery] string? sortField, [FromQuery] string? sortOrder, [FromQuery] int? empNumber,
        [FromQuery] string? includeEmployees, [FromQuery(Name = "statuses")] int[]? statuses, [FromQuery(Name = "statuses[]")] int[]? statusesBracket,
        [FromQuery] int? subunitId, [FromQuery] int? leaveTypeId, [FromQuery] string? fromDate, [FromQuery] string? toDate, CancellationToken ct)
        => ListCore(limit, offset, sortField, sortOrder, empNumber, includeEmployees, statuses, statusesBracket, subunitId, leaveTypeId, fromDate, toDate, ct);

    [HttpPost]
    public Task<IActionResult> Create([FromBody] LeaveRequestBody body, [FromQuery] string? model, CancellationToken ct) => CreateCore(body, model, ct);
}

public sealed record BulkLeaveItem(int? LeaveId, string? Action);

public sealed record BulkLeaveRequestItem(int? LeaveRequestId, string? Action);

public sealed record BulkLeaveBody(IReadOnlyList<BulkLeaveItem>? Data);

public sealed record BulkLeaveRequestBody(IReadOnlyList<BulkLeaveRequestItem>? Data);

public sealed record CommentBody(string? Comment);

/// <summary>The leave days of a request and actions on single days (LeaveAPI, BulkLeaveAPI).</summary>
[ApiController]
public sealed class LeavesController : ControllerBase
{
    private readonly LeaveItemService _service;
    private readonly CurrentUser _current;

    public LeavesController(LeaveItemService service, CurrentUser current)
    {
        _service = service;
        _current = current;
    }

    public sealed record ActionBody(string? Action);

    [HttpGet("api/v2/leave/leave-requests/{leaveRequestId:int}/leaves")]
    [LegacyApi(@"OrangeHRM\Leave\Api\LeaveAPI")]
    public async Task<IActionResult> List(int leaveRequestId, [FromQuery] string? limit, [FromQuery] string? offset, [FromQuery] string? sortField, [FromQuery] string? sortOrder, CancellationToken ct)
    {
        var q = ListQuery.Parse(limit, offset, sortField, sortOrder, LeaveItemService.LeaveSortFields, "leave.date");
        var r = await _service.ListLeavesAsync(await _current.GetActorAsync(ct), leaveRequestId, q, ct);
        var meta = new Dictionary<string, object?> { ["total"] = r.Page.Total, ["employee"] = r.Employee, ["startDate"] = r.StartDate, ["endDate"] = r.EndDate };
        return Ok(new ApiEnvelope<IReadOnlyList<LeaveDetailedView>>(r.Page.Items, meta, new List<object>()));
    }

    [HttpGet("api/v2/leave/employees/leaves")]
    [LegacyApi(@"OrangeHRM\Leave\Api\EmployeeLeaveAPI")]
    public async Task<IActionResult> EmployeeLeaves(
        [FromQuery] string? limit, [FromQuery] string? offset, [FromQuery] string? sortField, [FromQuery] string? sortOrder, [FromQuery] int? empNumber,
        [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? includeEmployees,
        [FromQuery(Name = "statuses")] int[]? statuses, [FromQuery(Name = "statuses[]")] int[]? statusesBracket, CancellationToken ct)
    {
        var q = ListQuery.Parse(limit, offset, sortField, sortOrder, LeaveItemService.LeaveSortFields, "leave.date");
        var all = (statuses ?? Array.Empty<int>()).Concat(statusesBracket ?? Array.Empty<int>()).ToList();
        var (page, _) = await _service.ListEmployeeLeavesAsync(await _current.GetActorAsync(ct), empNumber, fromDate, toDate, includeEmployees, all.Count == 0 ? null : all, q, ct);
        return Ok(ApiResponse.List<EmployeeLeaveView>(page.Items, page.Total));
    }

    [HttpPut("api/v2/leave/leaves/{leaveId:int}")]
    [LegacyApi(@"OrangeHRM\Leave\Api\LeaveAPI")]
    public async Task<IActionResult> Update(int leaveId, [FromBody] ActionBody body, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.ChangeLeaveAsync(await _current.GetActorAsync(ct), leaveId, body.Action, ct)));

    [HttpPut("api/v2/leave/leaves/bulk")]
    [LegacyApi(@"OrangeHRM\Leave\Api\BulkLeaveAPI")]
    public async Task<IActionResult> Bulk([FromBody] BulkLeaveBody body, CancellationToken ct)
    {
        var items = (body.Data ?? throw new InvalidParamApiException("data", "Required")).Select(i => new BulkAction(i.LeaveId ?? 0, i.Action)).ToList();
        var result = await _service.BulkLeavesAsync(await _current.GetActorAsync(ct), items, ct);
        return Ok(ApiResponse.List<LeaveView>(result, result.Count));
    }

    [HttpPut("api/v2/leave/employees/leave-requests/bulk")]
    [LegacyApi(@"OrangeHRM\Leave\Api\EmployeeBulkLeaveRequestAPI")]
    public async Task<IActionResult> BulkRequests([FromBody] BulkLeaveRequestBody body, CancellationToken ct)
    {
        var items = (body.Data ?? throw new InvalidParamApiException("data", "Required")).Select(i => new BulkAction(i.LeaveRequestId ?? 0, i.Action)).ToList();
        var result = await _service.BulkRequestsAsync(await _current.GetActorAsync(ct), items, ct);
        return Ok(ApiResponse.List<LeaveRequestView>(result, result.Count));
    }
}

/// <summary>Comments of a leave request (LeaveRequestCommentAPI) and of a single leave day (LeaveCommentAPI).</summary>
[ApiController]
public sealed class LeaveCommentsController : ControllerBase
{
    private readonly LeaveItemService _service;
    private readonly CurrentUser _current;

    public LeaveCommentsController(LeaveItemService service, CurrentUser current)
    {
        _service = service;
        _current = current;
    }

    [HttpGet("api/v2/leave/leave-requests/{leaveRequestId:int}/leave-comments")]
    [LegacyApi(@"OrangeHRM\Leave\Api\LeaveRequestCommentAPI")]
    public async Task<IActionResult> ListForRequest(int leaveRequestId, [FromQuery] string? limit, [FromQuery] string? offset, [FromQuery] string? sortField, [FromQuery] string? sortOrder, CancellationToken ct)
    {
        var q = ListQuery.Parse(limit, offset, sortField, sortOrder, LeaveItemService.RequestCommentSortFields, "leaveRequestComment.createdAt");
        var page = await _service.ListRequestCommentsAsync(await _current.GetActorAsync(ct), leaveRequestId, q, ct);
        return Ok(ApiResponse.List<CommentView>(page.Items, page.Total));
    }

    [HttpPost("api/v2/leave/leave-requests/{leaveRequestId:int}/leave-comments")]
    [LegacyApi(@"OrangeHRM\Leave\Api\LeaveRequestCommentAPI")]
    public async Task<IActionResult> AddForRequest(int leaveRequestId, [FromBody] CommentBody body, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.AddRequestCommentAsync(await _current.GetActorAsync(ct), leaveRequestId, body.Comment, ct)));

    [HttpGet("api/v2/leave/leaves/{leaveId:int}/leave-comments")]
    [LegacyApi(@"OrangeHRM\Leave\Api\LeaveCommentAPI")]
    public async Task<IActionResult> ListForLeave(int leaveId, [FromQuery] string? limit, [FromQuery] string? offset, [FromQuery] string? sortField, [FromQuery] string? sortOrder, CancellationToken ct)
    {
        var q = ListQuery.Parse(limit, offset, sortField, sortOrder, LeaveItemService.LeaveCommentSortFields, "leaveComment.createdAt");
        var page = await _service.ListLeaveCommentsAsync(await _current.GetActorAsync(ct), leaveId, q, ct);
        return Ok(ApiResponse.List<CommentView>(page.Items, page.Total));
    }

    [HttpPost("api/v2/leave/leaves/{leaveId:int}/leave-comments")]
    [LegacyApi(@"OrangeHRM\Leave\Api\LeaveCommentAPI")]
    public async Task<IActionResult> AddForLeave(int leaveId, [FromBody] CommentBody body, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.AddLeaveCommentAsync(await _current.GetActorAsync(ct), leaveId, body.Comment, ct)));
}

/// <summary>Leave balances (LeaveBalanceAPI, EmployeeLeaveBalanceAPI), eligible leave types (EligibleLeaveTypeAPI) and overlapping leave (LeaveOverlapAPI).</summary>
[ApiController]
public sealed class LeaveBalancesController : ControllerBase
{
    private readonly LeaveBalanceEndpointService _service;
    private readonly CurrentUser _current;

    public LeaveBalancesController(LeaveBalanceEndpointService service, CurrentUser current)
    {
        _service = service;
        _current = current;
    }

    /// <summary>Reads <c>duration[type]</c>, <c>duration[fromTime]</c>, <c>duration[toTime]</c> (or the dotted form) from the query string.</summary>
    private DurationInput? Duration(string name)
    {
        string? Read(string key) => Request.Query.TryGetValue(name + "[" + key + "]", out var v) ? v.ToString()
            : Request.Query.TryGetValue(name + "." + key, out var d) ? d.ToString() : null;
        var type = Read("type");
        var from = Read("fromTime");
        var to = Read("toTime");
        return type == null && from == null && to == null ? null : new DurationInput(type, from, to);
    }

    private LeaveRequestInput RangeInput(int? leaveTypeId, string? fromDate, string? toDate, string? partialOption)
        => new LeaveRequestInput(leaveTypeId, fromDate, toDate, null, Duration("duration"), Duration("endDuration"), partialOption);

    [HttpGet("api/v2/leave/leave-balance/leave-type/{leaveTypeId:int}")]
    [LegacyApi(@"OrangeHRM\Leave\Api\LeaveBalanceAPI")]
    public async Task<IActionResult> Balance(int leaveTypeId, [FromQuery] int? empNumber, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? partialOption, CancellationToken ct)
    {
        var r = await _service.BalanceOfTypeAsync(await _current.GetActorAsync(ct), leaveTypeId, empNumber, RangeInput(leaveTypeId, fromDate, toDate, partialOption), ct);
        var meta = new Dictionary<string, object?> { ["employee"] = r.Employee, ["leaveType"] = r.LeaveType };
        return Ok(ApiResponse.Ok(r.Result, meta));
    }

    [HttpGet("api/v2/leave/employees/leave-balances")]
    [LegacyApi(@"OrangeHRM\Leave\Api\EmployeeLeaveBalanceAPI")]
    public async Task<IActionResult> EmployeeBalances(
        [FromQuery] string? limit, [FromQuery] string? offset, [FromQuery] string? sortField, [FromQuery] string? sortOrder,
        [FromQuery] int? empNumber, [FromQuery] string? fromDate, [FromQuery] string? toDate, CancellationToken ct)
    {
        var q = ListQuery.Parse(limit, offset, sortField, sortOrder, new[] { "leaveType.name" }, "leaveType.name");
        var (items, total, emp) = await _service.EmployeeBalancesAsync(await _current.GetActorAsync(ct), empNumber, fromDate, toDate, q, ct);
        var meta = new Dictionary<string, object?> { ["total"] = total, ["empNumber"] = emp };
        return Ok(new ApiEnvelope<IReadOnlyList<EmployeeTypeBalance>>(items, meta, new List<object>()));
    }

    [HttpGet("api/v2/leave/leave-types/eligible")]
    [LegacyApi(@"OrangeHRM\Leave\Api\EligibleLeaveTypeAPI")]
    public async Task<IActionResult> Eligible([FromQuery] int? empNumber, [FromQuery] bool? includeAllocated, CancellationToken ct)
    {
        var (items, emp) = await _service.EligibleAsync(await _current.GetActorAsync(ct), empNumber, includeAllocated, ct);
        return Ok(new ApiEnvelope<IReadOnlyList<LeaveTypeView>>(items, new Dictionary<string, object?> { ["empNumber"] = emp }, new List<object>()));
    }

    [HttpPost("api/v2/leave/leave-types/eligible")]
    [HttpDelete("api/v2/leave/leave-types/eligible")]
    [LegacyApi(@"OrangeHRM\Leave\Api\EligibleLeaveTypeAPI")]
    public IActionResult EligibleNotImplemented() => StatusCode(StatusCodes.Status501NotImplemented);

    [HttpGet("api/v2/leave/overlap-leaves")]
    [LegacyApi(@"OrangeHRM\Leave\Api\LeaveOverlapAPI")]
    public async Task<IActionResult> Overlap([FromQuery] int? empNumber, [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? partialOption, CancellationToken ct)
    {
        var r = await _service.OverlapAsync(await _current.GetActorAsync(ct), empNumber, RangeInput(null, fromDate, toDate, partialOption), ct);
        var meta = new Dictionary<string, object?> { ["empNumber"] = r.EmpNumber, ["isWorkShiftLengthExceeded"] = r.IsWorkShiftLengthExceeded };
        return Ok(new ApiEnvelope<IReadOnlyList<LeaveView>>(r.Leaves, meta, new List<object>()));
    }
}

/// <summary>Leave reports (LeaveReportAPI, LeaveReportDataAPI).</summary>
[ApiController]
public sealed class LeaveReportsController : ControllerBase
{
    private readonly LeaveReportService _service;
    private readonly CurrentUser _current;

    public LeaveReportsController(LeaveReportService service, CurrentUser current)
    {
        _service = service;
        _current = current;
    }

    [HttpGet("api/v2/leave/reports")]
    [LegacyApi(@"OrangeHRM\Leave\Api\LeaveReportAPI")]
    public async Task<IActionResult> Definition([FromQuery] string? name, CancellationToken ct)
    {
        var d = await _service.GetDefinitionAsync(await _current.GetActorAsync(ct), name, ct);
        var data = new Dictionary<string, object?>
        {
            ["headers"] = d.Headers.Select(h => new { name = h.Name, prop = h.Prop, size = h.Size, pin = h.Pin, cellProperties = h.CellProperties }).ToList(),
            ["filters"] = new List<object>(),
        };
        return Ok(ApiResponse.Ok(data, new Dictionary<string, object?> { ["headers"] = null, ["filters"] = null }));
    }

    [HttpGet("api/v2/leave/reports/data")]
    [LegacyApi(@"OrangeHRM\Leave\Api\LeaveReportDataAPI")]
    public async Task<IActionResult> Data(
        [FromQuery] string? name, [FromQuery] string? limit, [FromQuery] string? offset, [FromQuery] string? sortField, [FromQuery] string? sortOrder,
        [FromQuery] int? empNumber, [FromQuery] int? leaveTypeId, [FromQuery] int? jobTitleId, [FromQuery] int? subunitId, [FromQuery] int? locationId,
        [FromQuery] string? includeEmployees, [FromQuery] string? fromDate, [FromQuery] string? toDate, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(name))
        {
            throw new InvalidParamApiException("name", "Required");
        }
        if (LeaveReportRules.Definition(name) == null)
        {
            throw new BadRequestApiException("Invalid report name");
        }
        var actor = await _current.GetActorAsync(ct);
        ReportDataResult r;
        if (name == LeaveReportRules.LeaveTypeReport)
        {
            var q = ListQuery.Parse(limit, offset, sortField, sortOrder, LeaveReportRules.EmployeeSortFields, "employee.lastName");
            r = await _service.LeaveTypeDataAsync(actor, leaveTypeId, jobTitleId, subunitId, locationId, includeEmployees, fromDate, toDate, q, ct);
        }
        else
        {
            var q = ListQuery.Parse(limit, offset, sortField, sortOrder, LeaveReportRules.TypeSortFields, "leaveType.name", allowUnlimited: true);
            r = await _service.EmployeeDataAsync(actor, name, empNumber, fromDate, toDate, q, ct);
        }
        return Ok(new ApiEnvelope<IReadOnlyList<Dictionary<string, object?>>>(r.Rows, r.Meta, new List<object>()));
    }
}
