using Microsoft.AspNetCore.Mvc;
using Ohrm.Api.Security;
using Ohrm.Core.Admin;
using Ohrm.Core.Api;

namespace Ohrm.Api.Controllers;

/// <summary>Body of bulk-delete requests: <c>{"ids": [1, 2, 3]}</c>.</summary>
public sealed record IdsRequest(IReadOnlyList<int>? Ids);

/// <summary>Job titles (JobTitleAPI). Deleting is soft; see <see cref="JobTitleService"/>.</summary>
[ApiController]
[Route("api/v2/admin/job-titles")]
public sealed class JobTitlesController : ControllerBase
{
    private const string Api = @"OrangeHRM\Admin\Api\JobTitleAPI";

    private readonly JobTitleService _service;

    public JobTitlesController(JobTitleService service)
    {
        _service = service;
    }

    public sealed record JobTitleRequest(string? Title, string? Description, string? Note);

    [HttpGet]
    [LegacyApi(Api)]
    public async Task<IActionResult> List([FromQuery] string? limit, [FromQuery] string? offset, [FromQuery] string? sortField, [FromQuery] string? sortOrder, CancellationToken ct)
    {
        var q = ListQuery.Parse(limit, offset, sortField, sortOrder, JobTitleService.SortFields, "title", allowUnlimited: true);
        var page = await _service.ListAsync(q, ct);
        return Ok(ApiResponse.List<JobTitleView>(page.Items, page.Total));
    }

    [HttpGet("{id:int}")]
    [LegacyApi(Api)]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
    {
        return Ok(ApiResponse.Ok(await _service.GetAsync(id, ct)));
    }

    [HttpPost]
    [LegacyApi(Api)]
    public async Task<IActionResult> Create([FromBody] JobTitleRequest request, CancellationToken ct)
    {
        return Ok(ApiResponse.Ok(await _service.CreateAsync(new JobTitleInput(request.Title, request.Description, request.Note), ct)));
    }

    [HttpPut("{id:int}")]
    [LegacyApi(Api)]
    public async Task<IActionResult> Update(int id, [FromBody] JobTitleRequest request, CancellationToken ct)
    {
        return Ok(ApiResponse.Ok(await _service.UpdateAsync(id, new JobTitleInput(request.Title, request.Description, request.Note), ct)));
    }

    [HttpDelete]
    [LegacyApi(Api)]
    public async Task<IActionResult> Delete([FromBody] IdsRequest request, CancellationToken ct)
    {
        var deleted = await _service.DeleteAsync(IdList.Require(request.Ids), ct);
        return Ok(ApiResponse.Ok(deleted));
    }
}

/// <summary>Employment statuses (EmploymentStatusAPI).</summary>
[ApiController]
[Route("api/v2/admin/employment-statuses")]
public sealed class EmploymentStatusesController : ControllerBase
{
    private const string Api = @"OrangeHRM\Admin\Api\EmploymentStatusAPI";

    private readonly EmploymentStatusService _service;

    public EmploymentStatusesController(EmploymentStatusService service)
    {
        _service = service;
    }

    public sealed record NameRequest(string? Name);

    [HttpGet]
    [LegacyApi(Api)]
    public async Task<IActionResult> List([FromQuery] string? limit, [FromQuery] string? offset, [FromQuery] string? sortField, [FromQuery] string? sortOrder, CancellationToken ct)
    {
        var q = ListQuery.Parse(limit, offset, sortField, sortOrder, EmploymentStatusService.SortFields, "name", allowUnlimited: true);
        var page = await _service.ListAsync(q, ct);
        return Ok(ApiResponse.List<NameView>(page.Items, page.Total));
    }

    [HttpGet("{id:int}")]
    [LegacyApi(Api)]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
    {
        return Ok(ApiResponse.Ok(await _service.GetAsync(id, ct)));
    }

    [HttpPost]
    [LegacyApi(Api)]
    public async Task<IActionResult> Create([FromBody] NameRequest request, CancellationToken ct)
    {
        return Ok(ApiResponse.Ok(await _service.CreateAsync(new NameInput(request.Name), ct)));
    }

    [HttpPut("{id:int}")]
    [LegacyApi(Api)]
    public async Task<IActionResult> Update(int id, [FromBody] NameRequest request, CancellationToken ct)
    {
        return Ok(ApiResponse.Ok(await _service.UpdateAsync(id, new NameInput(request.Name), ct)));
    }

    [HttpDelete]
    [LegacyApi(Api)]
    public async Task<IActionResult> Delete([FromBody] IdsRequest request, CancellationToken ct)
    {
        var deleted = await _service.DeleteAsync(IdList.Require(request.Ids), ct);
        return Ok(ApiResponse.Ok(deleted));
    }
}

/// <summary>Job categories (JobCategoryAPI).</summary>
[ApiController]
[Route("api/v2/admin/job-categories")]
public sealed class JobCategoriesController : ControllerBase
{
    private const string Api = @"OrangeHRM\Admin\Api\JobCategoryAPI";

    private readonly JobCategoryService _service;

    public JobCategoriesController(JobCategoryService service)
    {
        _service = service;
    }

    public sealed record NameRequest(string? Name);

    [HttpGet]
    [LegacyApi(Api)]
    public async Task<IActionResult> List([FromQuery] string? limit, [FromQuery] string? offset, [FromQuery] string? sortField, [FromQuery] string? sortOrder, CancellationToken ct)
    {
        var q = ListQuery.Parse(limit, offset, sortField, sortOrder, JobCategoryService.SortFields, "name", allowUnlimited: true);
        var page = await _service.ListAsync(q, ct);
        return Ok(ApiResponse.List<NameView>(page.Items, page.Total));
    }

    [HttpGet("{id:int}")]
    [LegacyApi(Api)]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
    {
        return Ok(ApiResponse.Ok(await _service.GetAsync(id, ct)));
    }

    [HttpPost]
    [LegacyApi(Api)]
    public async Task<IActionResult> Create([FromBody] NameRequest request, CancellationToken ct)
    {
        return Ok(ApiResponse.Ok(await _service.CreateAsync(new NameInput(request.Name), ct)));
    }

    [HttpPut("{id:int}")]
    [LegacyApi(Api)]
    public async Task<IActionResult> Update(int id, [FromBody] NameRequest request, CancellationToken ct)
    {
        return Ok(ApiResponse.Ok(await _service.UpdateAsync(id, new NameInput(request.Name), ct)));
    }

    [HttpDelete]
    [LegacyApi(Api)]
    public async Task<IActionResult> Delete([FromBody] IdsRequest request, CancellationToken ct)
    {
        var deleted = await _service.DeleteAsync(IdList.Require(request.Ids), ct);
        return Ok(ApiResponse.Ok(deleted));
    }
}
