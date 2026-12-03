using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Ohrm.Api.Security;
using Ohrm.Core.Api;
using Ohrm.Domain;
using Ohrm.Domain.Entities;

namespace Ohrm.Api.Controllers;

/// <summary>
/// Reference implementation of a list endpoint: authorization by legacy API name, whitelisted sorting, limit/offset, <c>{data, meta.total, rels}</c> envelope.
/// Copy this shape for the other master-data endpoints (job titles, employment statuses, ...).
/// </summary>
[ApiController]
[Route("api/v2/admin/nationalities")]
public sealed class NationalitiesController : ControllerBase
{
    private static readonly string[] SortFields = { "name", "id" };

    private readonly OhrmDbContext _db;

    public NationalitiesController(OhrmDbContext db)
    {
        _db = db;
    }

    public sealed record NationalityDto(int Id, string Name);

    [HttpGet]
    [LegacyApi(@"OrangeHRM\Admin\Api\NationalityAPI")]
    public async Task<IActionResult> List(
        [FromQuery] string? limit,
        [FromQuery] string? offset,
        [FromQuery] string? sortField,
        [FromQuery] string? sortOrder,
        CancellationToken ct)
    {
        var q = ListQuery.Parse(limit, offset, sortField, sortOrder, SortFields, "name", allowUnlimited: true);

        IQueryable<Nationality> query = _db.Nationalities.AsNoTracking();
        var total = await query.CountAsync(ct);

        if (q.SortField == "id")
        {
            query = q.Descending ? query.OrderByDescending(n => n.Id) : query.OrderBy(n => n.Id);
        }
        else
        {
            query = q.Descending ? query.OrderByDescending(n => n.Name) : query.OrderBy(n => n.Name);
        }

        query = query.Skip(q.Offset);
        if (!q.Unlimited)
        {
            query = query.Take(q.Limit);
        }

        var items = await query.Select(n => new NationalityDto(n.Id, n.Name)).ToListAsync(ct);
        return Ok(ApiResponse.List<NationalityDto>(items, total));
    }
}
