using Microsoft.AspNetCore.Mvc;
using Ohrm.Api.Security;
using Ohrm.Core.Api;
using Ohrm.Core.Pim;
using Ohrm.Domain.Entities;

namespace Ohrm.Api.Controllers;

/// <summary>Employees (EmployeeAPI, EmployeeCountAPI), following OrangeHRM 5.9.1. model=default|detailed; the list is limited to the accessible employees.</summary>
[ApiController]
[Route("api/v2/pim/employees")]
public sealed class EmployeesController : ControllerBase
{
    private const string Api = @"OrangeHRM\Pim\Api\EmployeeAPI";
    private const string CountApi = @"OrangeHRM\Pim\Api\EmployeeCountAPI";

    private readonly EmployeeService _service;
    private readonly CurrentUser _current;

    public EmployeesController(EmployeeService service, CurrentUser current)
    {
        _service = service;
        _current = current;
    }

    public sealed record CreateRequest(string? FirstName, string? MiddleName, string? LastName, string? EmployeeId);

    private static void CheckFilters(string? name, string? nameOrId, string? model)
    {
        var errors = new Dictionary<string, string[]>();
        if (name != null && name.Length > EmployeeRules.FilterNameMax)
        {
            errors["name"] = new[] { "Should not exceed " + EmployeeRules.FilterNameMax + " characters" };
        }
        if (nameOrId != null && nameOrId.Length > EmployeeRules.FilterNameMax)
        {
            errors["nameOrId"] = new[] { "Should not exceed " + EmployeeRules.FilterNameMax + " characters" };
        }
        if (model != null && model != "default" && model != "detailed")
        {
            errors["model"] = new[] { "Should be one of: default, detailed" };
        }
        if (errors.Count > 0)
        {
            throw new InvalidParamApiException(errors);
        }
    }

    [HttpGet]
    [LegacyApi(Api)]
    public async Task<IActionResult> List(
        [FromQuery] string? limit, [FromQuery] string? offset, [FromQuery] string? sortField, [FromQuery] string? sortOrder,
        [FromQuery] string? nameOrId, [FromQuery] string? name, [FromQuery] string? employeeId, [FromQuery] int? empStatusId, [FromQuery] int? jobTitleId,
        [FromQuery] int? subunitId, [FromQuery(Name = "supervisorEmpNumbers")] int[]? supervisors, [FromQuery(Name = "supervisorEmpNumbers[]")] int[]? supervisorsBracket,
        [FromQuery] string? includeEmployees, [FromQuery] int? empNumber, [FromQuery] string? model, CancellationToken ct)
    {
        CheckFilters(name, nameOrId, model);
        var q = ListQuery.Parse(limit, offset, sortField, sortOrder, EmployeeRules.SortFields, "employee.lastName");
        var sups = (supervisors ?? Array.Empty<int>()).Concat(supervisorsBracket ?? Array.Empty<int>()).ToList();
        var filter = new EmployeeSearch(name, nameOrId, employeeId, empStatusId, jobTitleId, subunitId, null, sups.Count == 0 ? null : sups, includeEmployees);
        var page = await _service.ListAsync(await _current.GetActorAsync(ct), q, filter, empNumber, model == "detailed", ct);
        return Ok(ApiResponse.List<object>(page.Items, page.Total));
    }

    [HttpGet("count")]
    [LegacyApi(CountApi)]
    public async Task<IActionResult> Count(
        [FromQuery] string? nameOrId, [FromQuery] string? name, [FromQuery] string? employeeId, [FromQuery] int? empStatusId, [FromQuery] int? jobTitleId,
        [FromQuery] int? subunitId, [FromQuery] int? locationId, [FromQuery] string? includeEmployees, CancellationToken ct)
    {
        CheckFilters(name, nameOrId, null);
        var filter = new EmployeeSearch(name, nameOrId, employeeId, empStatusId, jobTitleId, subunitId, locationId, null, includeEmployees);
        return Ok(ApiResponse.Ok(new { count = await _service.CountAsync(filter, ct) }));
    }

    [HttpGet("{empNumber:int}")]
    [LegacyApi(Api)]
    public async Task<IActionResult> Get(int empNumber, [FromQuery] string? model, CancellationToken ct)
    {
        CheckFilters(null, null, model);
        return Ok(ApiResponse.Ok(await _service.GetAsync(await _current.GetActorAsync(ct), empNumber, model == "detailed", ct)));
    }

    [HttpPost]
    [LegacyApi(Api)]
    public async Task<IActionResult> Create([FromBody] CreateRequest r, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.CreateAsync(await _current.GetActorAsync(ct), new EmployeeCreateInput(r.FirstName, r.MiddleName, r.LastName, r.EmployeeId), ct)));

    [HttpDelete]
    [LegacyApi(Api)]
    public async Task<IActionResult> Delete([FromBody] IdsRequest r, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.DeleteAsync(await _current.GetActorAsync(ct), IdList.Require(r.Ids), ct)));
}

/// <summary>WorkShiftEmployeeAPI: employees without a work shift (the list the work shift form picks from).</summary>
[ApiController]
[Route("api/v2/admin/work-shifts/employees")]
[LegacyApi(@"OrangeHRM\Admin\Api\WorkShiftEmployeeAPI")]
public sealed class WorkShiftEmployeesController : ControllerBase
{
    private readonly EmployeeService _service;

    public WorkShiftEmployeesController(EmployeeService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? limit, [FromQuery] string? offset, [FromQuery] string? sortField, [FromQuery] string? sortOrder, [FromQuery] string? nameOrId, CancellationToken ct)
    {
        if (nameOrId != null && nameOrId.Length > 100)
        {
            throw new InvalidParamApiException("nameOrId", "Should not exceed 100 characters");
        }
        var q = ListQuery.Parse(limit, offset, sortField, sortOrder, EmployeeRules.SortFields, "employee.lastName");
        var page = await _service.AvailableForWorkShiftAsync(q, nameOrId, ct);
        return Ok(ApiResponse.List<object>(page.Items, page.Total));
    }
}

[ApiController]
[Route("api/v2/pim/employees/{empNumber:int}/personal-details")]
[LegacyApi(@"OrangeHRM\Pim\Api\EmployeePersonalDetailAPI")]
public sealed class EmployeePersonalDetailsController : ControllerBase
{
    private readonly EmployeeService _service;
    private readonly CurrentUser _current;

    public EmployeePersonalDetailsController(EmployeeService service, CurrentUser current)
    {
        _service = service;
        _current = current;
    }

    public sealed record PersonalDetailsRequest(
        string? FirstName, string? MiddleName, string? LastName, string? EmployeeId, string? OtherId, string? DrivingLicenseNo,
        string? DrivingLicenseExpiredDate, int? Gender, string? MaritalStatus, int? NationalityId, string? Birthday);

    [HttpGet]
    public async Task<IActionResult> Get(int empNumber, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.GetPersonalDetailsAsync(await _current.GetActorAsync(ct), empNumber, ct)));

    [HttpPut]
    public async Task<IActionResult> Update(int empNumber, [FromBody] PersonalDetailsRequest r, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.UpdatePersonalDetailsAsync(await _current.GetActorAsync(ct), empNumber, new PersonalDetailsInput(
            r.FirstName, r.MiddleName, r.LastName, r.EmployeeId, r.OtherId, r.DrivingLicenseNo, r.DrivingLicenseExpiredDate, r.Gender, r.MaritalStatus, r.NationalityId, r.Birthday), ct)));
}

[ApiController]
[Route("api/v2/pim/employees/{empNumber:int}/job-details")]
[LegacyApi(@"OrangeHRM\Pim\Api\EmployeeJobDetailAPI")]
public sealed class EmployeeJobDetailsController : ControllerBase
{
    private readonly EmployeeService _service;
    private readonly CurrentUser _current;

    public EmployeeJobDetailsController(EmployeeService service, CurrentUser current)
    {
        _service = service;
        _current = current;
    }

    public sealed record JobDetailsRequest(int? JobTitleId, int? EmpStatusId, int? JobCategoryId, int? SubunitId, int? LocationId, string? JoinedDate);

    [HttpGet]
    public async Task<IActionResult> Get(int empNumber, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.GetJobDetailsAsync(await _current.GetActorAsync(ct), empNumber, ct)));

    [HttpPut]
    public async Task<IActionResult> Update(int empNumber, [FromBody] JobDetailsRequest r, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.UpdateJobDetailsAsync(await _current.GetActorAsync(ct), empNumber,
            new JobDetailsInput(r.JobTitleId, r.EmpStatusId, r.JobCategoryId, r.SubunitId, r.LocationId, r.JoinedDate), ct)));
}

/// <summary>Terminations (EmployeeTerminationAPI): POST terminate, DELETE re-activate, GET/PUT a single record by id; no collection GET (501).</summary>
[ApiController]
[LegacyApi(@"OrangeHRM\Pim\Api\EmployeeTerminationAPI")]
public sealed class EmployeeTerminationController : ControllerBase
{
    private readonly TerminationService _service;
    private readonly CurrentUser _current;

    public EmployeeTerminationController(TerminationService service, CurrentUser current)
    {
        _service = service;
        _current = current;
    }

    public sealed record TerminationRequest(string? Date, int? TerminationReasonId, string? Note);

    [HttpGet("api/v2/pim/employees/{empNumber:int}/terminations")]
    public IActionResult GetAll(int empNumber) => StatusCode(StatusCodes.Status501NotImplemented);

    [HttpGet("api/v2/pim/employees/{empNumber:int}/terminations/{id:int}")]
    public async Task<IActionResult> Get(int empNumber, int id, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.GetAsync(await _current.GetActorAsync(ct), empNumber, id, ct)));

    [HttpPost("api/v2/pim/employees/{empNumber:int}/terminations")]
    public async Task<IActionResult> Terminate(int empNumber, [FromBody] TerminationRequest r, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.TerminateAsync(await _current.GetActorAsync(ct), empNumber, new TerminationInput(r.Date, r.TerminationReasonId, r.Note), ct)));

    [HttpPut("api/v2/pim/employees/{empNumber:int}/terminations/{id:int}")]
    public async Task<IActionResult> Update(int empNumber, int id, [FromBody] TerminationRequest r, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.UpdateAsync(await _current.GetActorAsync(ct), empNumber, id, new TerminationInput(r.Date, r.TerminationReasonId, r.Note), ct)));

    [HttpDelete("api/v2/pim/employees/{empNumber:int}/terminations")]
    public async Task<IActionResult> Activate(int empNumber, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.ActivateAsync(await _current.GetActorAsync(ct), empNumber, ct)));
}

public abstract class ReportToControllerBase : ControllerBase
{
    private readonly ReportToService _service;
    private readonly CurrentUser _current;
    private readonly bool _supervisors;

    protected ReportToControllerBase(ReportToService service, CurrentUser current, bool supervisors)
    {
        _service = service;
        _current = current;
        _supervisors = supervisors;
    }

    public sealed record LinkRequest(int? EmpNumber, int? ReportingMethodId);

    public sealed record MethodRequest(int? ReportingMethodId);

    [HttpGet]
    public async Task<IActionResult> List(int empNumber, [FromQuery] string? limit, [FromQuery] string? offset, [FromQuery] string? sortField, [FromQuery] string? sortOrder, CancellationToken ct)
    {
        var field = ReportToService.SortField(_supervisors);
        var q = ListQuery.Parse(limit, offset, sortField, sortOrder, new[] { field }, field, allowUnlimited: true);
        var page = await _service.ListAsync(await _current.GetActorAsync(ct), empNumber, _supervisors, q, ct);
        return Ok(ApiResponse.List<object>(page.Items, page.Total));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int empNumber, int id, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.GetAsync(await _current.GetActorAsync(ct), empNumber, id, _supervisors, ct)));

    [HttpPost]
    public async Task<IActionResult> Add(int empNumber, [FromBody] LinkRequest r, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.AddAsync(await _current.GetActorAsync(ct), empNumber, _supervisors, new ReportToInput(r.EmpNumber, r.ReportingMethodId), ct)));

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int empNumber, int id, [FromBody] MethodRequest r, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.UpdateAsync(await _current.GetActorAsync(ct), empNumber, id, _supervisors, r.ReportingMethodId, ct)));

    [HttpDelete]
    public async Task<IActionResult> Delete(int empNumber, [FromBody] IdsRequest r, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.DeleteAsync(await _current.GetActorAsync(ct), empNumber, _supervisors, IdList.Require(r.Ids), ct)));
}

[ApiController]
[Route("api/v2/pim/employees/{empNumber:int}/supervisors")]
[LegacyApi(@"OrangeHRM\Pim\Api\EmployeeSupervisorAPI")]
public sealed class EmployeeSupervisorsController : ReportToControllerBase
{
    public EmployeeSupervisorsController(ReportToService service, CurrentUser current) : base(service, current, true) { }
}

[ApiController]
[Route("api/v2/pim/employees/{empNumber:int}/subordinates")]
[LegacyApi(@"OrangeHRM\Pim\Api\EmployeeSubordinateAPI")]
public sealed class EmployeeSubordinatesController : ReportToControllerBase
{
    public EmployeeSubordinatesController(ReportToService service, CurrentUser current) : base(service, current, false) { }
}

/// <summary>EmployeeAllowedReportToEmployeeAPI: who may still be added as supervisor or subordinate.</summary>
[ApiController]
[Route("api/v2/pim/employees/{empNumber:int}/report-to/allowed")]
[LegacyApi(@"OrangeHRM\Pim\Api\EmployeeAllowedReportToEmployeeAPI")]
public sealed class EmployeeAllowedReportToController : ControllerBase
{
    private readonly ReportToService _service;
    private readonly EmployeeService _employees;
    private readonly CurrentUser _current;

    public EmployeeAllowedReportToController(ReportToService service, EmployeeService employees, CurrentUser current)
    {
        _service = service;
        _employees = employees;
        _current = current;
    }

    [HttpGet]
    public async Task<IActionResult> List(int empNumber, [FromQuery] string? limit, [FromQuery] string? offset, [FromQuery] string? sortField, [FromQuery] string? sortOrder, [FromQuery] string? nameOrId, CancellationToken ct)
    {
        if (nameOrId != null && nameOrId.Length > 100)
        {
            throw new InvalidParamApiException("nameOrId", "Should not exceed 100 characters");
        }
        var q = ListQuery.Parse(limit, offset, sortField, sortOrder, EmployeeRules.SortFields, "employee.lastName");
        var page = await _service.AllowedAsync(await _current.GetActorAsync(ct), empNumber, q, nameOrId, _employees, ct);
        return Ok(ApiResponse.List<EmployeeBasic>(page.Items, page.Total));
    }
}

[ApiController]
[Route("api/v2/pim/reporting-methods")]
[LegacyApi(@"OrangeHRM\Pim\Api\ReportingMethodConfigurationAPI")]
public sealed class ReportingMethodsController : NamedController<ReportingMethod>
{
    public ReportingMethodsController(ReportingMethodService service) : base(service) { }
}

[ApiController]
[Route("api/v2/pim/termination-reasons")]
[LegacyApi(@"OrangeHRM\Pim\Api\TerminationReasonConfigurationAPI")]
public sealed class TerminationReasonsController : NamedController<TerminationReason>
{
    public TerminationReasonsController(TerminationReasonService service) : base(service) { }
}
