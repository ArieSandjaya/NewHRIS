using Microsoft.EntityFrameworkCore;
using Ohrm.Core.Api;
using Ohrm.Domain;
using Ohrm.Domain.Entities;

namespace Ohrm.Core.Leave;

public sealed record LeaveTypeInput(string? Name, bool? Situational);

public sealed record LeaveTypeView(int Id, string Name, bool Deleted, bool Situational);

// ------------------------------------------------------------------------------------------------------------------------
// Leave types, following OrangeHRM 5.9.1 LeaveTypeAPI/LeaveTypeDao: name required <= 50 and unique among ALL rows (deleted ones too);
// situational is a required boolean. The list shows only non-deleted types, filtered by an EXACT name, sort field leaveType.name.
// Single GET and PUT work on deleted types as well; DELETE only marks the non-deleted ids as deleted (404 when none).
// The eligible-leave-types endpoint depends on entitlements and is part of the next stage.
// ------------------------------------------------------------------------------------------------------------------------
public sealed class LeaveTypeService
{
    public const int NameMax = 50;
    public static readonly IReadOnlyCollection<string> SortFields = new[] { "leaveType.name" };

    private readonly OhrmDbContext _db;

    public LeaveTypeService(OhrmDbContext db)
    {
        _db = db;
    }

    private static LeaveTypeView ToView(LeaveType t) => new LeaveTypeView((int)t.Id, t.Name, t.Deleted, t.Situational);

    public async Task<PagedResult<LeaveTypeView>> ListAsync(ListQuery q, string? name, CancellationToken ct = default)
    {
        IQueryable<LeaveType> query = _db.LeaveTypes.AsNoTracking().Where(t => !t.Deleted);
        if (!string.IsNullOrEmpty(name))
        {
            query = query.Where(t => t.Name == name);
        }
        var total = await query.CountAsync(ct);
        query = q.Descending ? query.OrderByDescending(t => t.Name) : query.OrderBy(t => t.Name);
        query = query.Skip(q.Offset);
        if (!q.Unlimited)
        {
            query = query.Take(q.Limit);
        }
        return new PagedResult<LeaveTypeView>((await query.ToListAsync(ct)).Select(ToView).ToList(), total);
    }

    public async Task<LeaveTypeView> GetAsync(int id, CancellationToken ct = default)
    {
        var row = await _db.LeaveTypes.AsNoTracking().FirstOrDefaultAsync(t => t.Id == (uint)id, ct);
        return row == null ? throw new NotFoundApiException() : ToView(row);
    }

    public async Task<LeaveTypeView> CreateAsync(LeaveTypeInput input, CancellationToken ct = default)
    {
        await ValidateAsync(input, null, ct);
        var entity = new LeaveType { Name = input.Name!, Situational = input.Situational!.Value };
        _db.LeaveTypes.Add(entity);
        await _db.SaveChangesAsync(ct);
        return ToView(entity);
    }

    public async Task<LeaveTypeView> UpdateAsync(int id, LeaveTypeInput input, CancellationToken ct = default)
    {
        await ValidateAsync(input, id, ct);
        var entity = await _db.LeaveTypes.FirstOrDefaultAsync(t => t.Id == (uint)id, ct);
        if (entity == null)
        {
            throw new NotFoundApiException();
        }
        entity.Name = input.Name!;
        entity.Situational = input.Situational!.Value;
        await _db.SaveChangesAsync(ct);
        return ToView(entity);
    }

    public async Task<IReadOnlyList<int>> DeleteAsync(IReadOnlyList<int> ids, CancellationToken ct = default)
    {
        var wanted = ids.Select(i => (uint)i).ToList();
        var rows = await _db.LeaveTypes.Where(t => wanted.Contains(t.Id) && !t.Deleted).ToListAsync(ct);
        if (rows.Count == 0)
        {
            throw new NotFoundApiException();
        }
        foreach (var row in rows)
        {
            row.Deleted = true;
        }
        await _db.SaveChangesAsync(ct);
        return rows.Select(r => (int)r.Id).ToList();
    }

    private async Task ValidateAsync(LeaveTypeInput input, int? ignoreId, CancellationToken ct)
    {
        var errors = new FieldErrors();
        errors.RequireString("name", input.Name, NameMax);
        if (input.Situational == null)
        {
            errors.Add("situational", "Required");
        }
        errors.ThrowIfAny();
        var name = input.Name!;
        var ignore = ignoreId == null ? (uint?)null : (uint)ignoreId.Value;
        if (await _db.LeaveTypes.AnyAsync(t => t.Name == name && (ignore == null || t.Id != ignore), ct))
        {
            errors.Add("name", "Already exists");
            errors.ThrowIfAny();
        }
    }
}
