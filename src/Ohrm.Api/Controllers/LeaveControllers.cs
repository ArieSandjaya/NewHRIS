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
