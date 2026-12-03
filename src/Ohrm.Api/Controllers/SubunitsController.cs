using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Ohrm.Api.Security;
using Ohrm.Core.Api;
using Ohrm.Core.Organization;

namespace Ohrm.Api.Controllers;

/// <summary>Organization structure (SubunitAPI). Supervisors may read; only Admin may change (see the seed permissions).</summary>
[ApiController]
[Route("api/v2/admin/subunits")]
public sealed class SubunitsController : ControllerBase
{
    private const string Api = @"OrangeHRM\Admin\Api\SubunitAPI";

    private readonly SubunitService _service;

    public SubunitsController(SubunitService service)
    {
        _service = service;
    }

    public sealed record SubunitRequest(int? ParentId, string? Name, string? UnitId, string? Description);

    public sealed record SubunitDto(int Id, string Name, string? UnitId, string? Description, int Level, int Left, int Right);

    private static SubunitDto ToDto(SubunitView s) => new SubunitDto(s.Id, s.Name, s.UnitId, s.Description, s.Level, s.Left, s.Right);

    /// <summary><c>mode=list</c> (default) returns the flat list in tree order; <c>mode=tree</c> returns nested nodes. <c>depth</c> limits the levels.</summary>
    [HttpGet]
    [LegacyApi(Api)]
    public async Task<IActionResult> List([FromQuery] string? mode, [FromQuery] string? depth, CancellationToken ct)
    {
        var errors = new FieldErrors();
        int? depthValue = null;
        if (!string.IsNullOrEmpty(depth))
        {
            if (int.TryParse(depth, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) && parsed >= 1)
            {
                depthValue = parsed;
            }
            else
            {
                errors.Add("depth", "Should be a positive integer");
            }
        }
        if (!string.IsNullOrEmpty(mode) && mode != "list" && mode != "tree")
        {
            errors.Add("mode", "Should be one of: list, tree");
        }
        errors.ThrowIfAny();

        var items = await _service.GetAllAsync(depthValue, ct);
        if (mode == "tree")
        {
            return Ok(ApiResponse.List<SubunitTreeNode>(SubunitTreeBuilder.Build(items), items.Count));
        }
        return Ok(ApiResponse.List<SubunitDto>(items.Select(ToDto).ToList(), items.Count));
    }

    [HttpGet("{id:int}")]
    [LegacyApi(Api)]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
    {
        return Ok(ApiResponse.Ok(ToDto(await _service.GetAsync(id, ct))));
    }

    [HttpPost]
    [LegacyApi(Api)]
    public async Task<IActionResult> Create([FromBody] SubunitRequest request, CancellationToken ct)
    {
        if (request.ParentId is null || request.ParentId <= 0)
        {
            throw new InvalidParamApiException("parentId", "Required");
        }
        var created = await _service.AddAsync(request.ParentId.Value, new SubunitInput(request.Name, request.UnitId, request.Description), ct);
        return Ok(ApiResponse.Ok(ToDto(created)));
    }

    [HttpPut("{id:int}")]
    [LegacyApi(Api)]
    public async Task<IActionResult> Update(int id, [FromBody] SubunitRequest request, CancellationToken ct)
    {
        var updated = await _service.UpdateAsync(id, new SubunitInput(request.Name, request.UnitId, request.Description), ct);
        return Ok(ApiResponse.Ok(ToDto(updated)));
    }

    [HttpDelete("{id:int}")]
    [LegacyApi(Api)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        return Ok(ApiResponse.Ok(ToDto(await _service.DeleteAsync(id, ct))));
    }
}
