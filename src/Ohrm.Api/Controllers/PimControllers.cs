using Microsoft.AspNetCore.Mvc;
using Ohrm.Api.Security;
using Ohrm.Core.Api;
using Ohrm.Core.Pim;
using Ohrm.Domain.Entities;

namespace Ohrm.Api.Controllers;

/// <summary>Employees (EmployeeAPI): the list is filtered by the caller's role (Admin all, Supervisor self + subordinates, ESS self).</summary>
[ApiController]
[Route("api/v2/pim/employees")]
[LegacyApi(@"OrangeHRM\Pim\Api\EmployeeAPI")]
public sealed class EmployeesController : ControllerBase
{
    private readonly EmployeeService _service;
    private readonly CurrentUser _current;

    public EmployeesController(EmployeeService service, CurrentUser current)
    {
        _service = service;
        _current = current;
    }

    public sealed record CreateRequest(string? FirstName, string? MiddleName, string? LastName, string? EmployeeId);

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? limit, [FromQuery] string? offset, [FromQuery] string? sortField, [FromQuery] string? sortOrder,
        [FromQuery] string? nameOrId, [FromQuery] string? employeeId, [FromQuery] int? empStatusId, [FromQuery] int? jobTitleId,
        [FromQuery] int? subunitId, [FromQuery] int? supervisorEmpNumber, [FromQuery] string? includeEmployees, CancellationToken ct)
    {
        var q = ListQuery.Parse(limit, offset, sortField, sortOrder, EmployeeService.SortFields, "firstName");
        var filter = new EmployeeListFilter(nameOrId, employeeId, empStatusId, jobTitleId, subunitId, supervisorEmpNumber, includeEmployees);
        var page = await _service.ListAsync(await _current.GetActorAsync(ct), q, filter, ct);
        return Ok(ApiResponse.List<EmployeeListItem>(page.Items, page.Total));
    }

    [HttpGet("{empNumber:int}")]
    public async Task<IActionResult> Get(int empNumber, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.GetAsync(await _current.GetActorAsync(ct), empNumber, ct)));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateRequest r, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.CreateAsync(new EmployeeCreateInput(r.FirstName, r.MiddleName, r.LastName, r.EmployeeId), ct)));

    [HttpDelete]
    public async Task<IActionResult> Delete([FromBody] IdsRequest r, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.DeleteAsync(await _current.GetActorAsync(ct), IdList.Require(r.Ids), ct)));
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

    public sealed record JobDetailsRequest(int? JobTitleId, int? JobCategoryId, int? SubunitId, int? EmploymentStatusId, string? JoinedDate);

    [HttpGet]
    public async Task<IActionResult> Get(int empNumber, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.GetJobDetailsAsync(await _current.GetActorAsync(ct), empNumber, ct)));

    [HttpPut]
    public async Task<IActionResult> Update(int empNumber, [FromBody] JobDetailsRequest r, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.UpdateJobDetailsAsync(await _current.GetActorAsync(ct), empNumber,
            new JobDetailsInput(r.JobTitleId, r.JobCategoryId, r.SubunitId, r.EmploymentStatusId, r.JoinedDate), ct)));
}

/// <summary>Termination (EmployeeTerminationAPI): GET the record (data is null when not terminated), POST terminate, DELETE re-activate.</summary>
[ApiController]
[Route("api/v2/pim/employees/{empNumber:int}/employee-termination")]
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

    [HttpGet]
    public async Task<IActionResult> Get(int empNumber, CancellationToken ct)
        => Ok(ApiResponse.Ok<TerminationView?>(await _service.GetAsync(await _current.GetActorAsync(ct), empNumber, ct)));

    [HttpPost]
    public async Task<IActionResult> Terminate(int empNumber, [FromBody] TerminationRequest r, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.TerminateAsync(await _current.GetActorAsync(ct), empNumber, new TerminationInput(r.Date, r.TerminationReasonId, r.Note), ct)));

    [HttpDelete]
    public async Task<IActionResult> Activate(int empNumber, CancellationToken ct)
    {
        await _service.ActivateAsync(await _current.GetActorAsync(ct), empNumber, ct);
        return Ok(ApiResponse.Ok(new { empNumber }));
    }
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

    [HttpGet]
    public async Task<IActionResult> List(int empNumber, [FromQuery] string? limit, [FromQuery] string? offset, [FromQuery] string? sortField, [FromQuery] string? sortOrder, CancellationToken ct)
    {
        var q = ListQuery.Parse(limit, offset, sortField, sortOrder, ReportToService.SortFields, "name", allowUnlimited: true);
        var page = await _service.ListAsync(await _current.GetActorAsync(ct), empNumber, _supervisors, q, ct);
        return Ok(ApiResponse.List<ReportToView>(page.Items, page.Total));
    }

    protected async Task<IActionResult> AddCore(int empNumber, int? otherEmpNumber, int? reportingMethodId, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.AddAsync(await _current.GetActorAsync(ct), empNumber, _supervisors, new ReportToInput(otherEmpNumber, reportingMethodId), ct)));

    protected async Task<IActionResult> UpdateCore(int empNumber, int otherEmpNumber, int? reportingMethodId, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.UpdateAsync(await _current.GetActorAsync(ct), empNumber, otherEmpNumber, _supervisors, reportingMethodId, ct)));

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

    public sealed record SupervisorRequest(int? SupervisorEmpNumber, int? ReportingMethodId);

    public sealed record MethodRequest(int? ReportingMethodId);

    [HttpPost]
    public Task<IActionResult> Add(int empNumber, [FromBody] SupervisorRequest r, CancellationToken ct) => AddCore(empNumber, r.SupervisorEmpNumber, r.ReportingMethodId, ct);

    [HttpPut("{supervisorEmpNumber:int}")]
    public Task<IActionResult> Update(int empNumber, int supervisorEmpNumber, [FromBody] MethodRequest r, CancellationToken ct) => UpdateCore(empNumber, supervisorEmpNumber, r.ReportingMethodId, ct);
}

[ApiController]
[Route("api/v2/pim/employees/{empNumber:int}/subordinates")]
[LegacyApi(@"OrangeHRM\Pim\Api\EmployeeSubordinateAPI")]
public sealed class EmployeeSubordinatesController : ReportToControllerBase
{
    public EmployeeSubordinatesController(ReportToService service, CurrentUser current) : base(service, current, false) { }

    public sealed record SubordinateRequest(int? SubordinateEmpNumber, int? ReportingMethodId);

    public sealed record MethodRequest(int? ReportingMethodId);

    [HttpPost]
    public Task<IActionResult> Add(int empNumber, [FromBody] SubordinateRequest r, CancellationToken ct) => AddCore(empNumber, r.SubordinateEmpNumber, r.ReportingMethodId, ct);

    [HttpPut("{subordinateEmpNumber:int}")]
    public Task<IActionResult> Update(int empNumber, int subordinateEmpNumber, [FromBody] MethodRequest r, CancellationToken ct) => UpdateCore(empNumber, subordinateEmpNumber, r.ReportingMethodId, ct);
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
