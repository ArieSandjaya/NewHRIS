using Microsoft.EntityFrameworkCore;
using Ohrm.Core.Api;
using Ohrm.Domain;
using Ohrm.Domain.Entities;

namespace Ohrm.Core.Organization;

public sealed record SubunitInput(string? Name, string? UnitId, string? Description);

public sealed record SubunitView(int Id, string Name, string? UnitId, string? Description, int Level, int Left, int Right);

public sealed class SubunitTreeNode
{
    public SubunitTreeNode(int id, string? unitId, string name, int level)
    {
        Id = id;
        UnitId = unitId;
        Name = name;
        Level = level;
    }

    public int Id { get; }

    public string? UnitId { get; }

    public string Name { get; }

    public int Level { get; }

    public List<SubunitTreeNode> Children { get; } = new List<SubunitTreeNode>();
}

/// <summary>Turns the flat, lft-ordered subunit list into a tree (SubunitTreeModel::toTree in the PHP app).</summary>
public static class SubunitTreeBuilder
{
    public static IReadOnlyList<SubunitTreeNode> Build(IReadOnlyList<SubunitView> ordered)
    {
        var roots = new List<SubunitTreeNode>();
        var stack = new List<SubunitTreeNode>();
        foreach (var s in ordered)
        {
            var node = new SubunitTreeNode(s.Id, s.UnitId, s.Name, s.Level);
            while (stack.Count > 0 && stack[stack.Count - 1].Level >= node.Level)
            {
                stack.RemoveAt(stack.Count - 1);
            }
            if (stack.Count == 0)
            {
                roots.Add(node);
            }
            else
            {
                stack[stack.Count - 1].Children.Add(node);
            }
            stack.Add(node);
        }
        return roots;
    }
}

/// <summary>
/// The organization structure (<c>ohrm_subunit</c>), stored as a nested set: every node has <c>lft</c>/<c>rgt</c> numbers that
/// enclose those of its descendants. Rules from SubunitAPI: names are unique across the tree, the root (level 0) cannot be deleted,
/// a new unit becomes the LAST child of its parent, deleting a unit deletes its whole subtree.
/// <para>
/// The three-statement shifts below were verified by tools/verify/nested_set_sim.py (36,000 random add/delete operations, invariants
/// checked after each). All modifications run in one transaction that first locks the root row, which serializes tree changes.
/// </para>
/// </summary>
public sealed class SubunitService
{
    public const int NameMaxLength = 100;
    public const int UnitIdMaxLength = 100;
    public const int DescriptionMaxLength = 400;

    private readonly OhrmDbContext _db;

    public SubunitService(OhrmDbContext db)
    {
        _db = db;
    }

    private static SubunitView ToView(Subunit s)
    {
        return new SubunitView(s.Id, s.Name, s.UnitId, s.Description, s.Level ?? 0, s.Lft ?? 0, s.Rgt ?? 0);
    }

    /// <summary>All units in tree order (by lft), optionally limited to <paramref name="depth"/> levels below the root.</summary>
    public async Task<IReadOnlyList<SubunitView>> GetAllAsync(int? depth, CancellationToken ct = default)
    {
        IQueryable<Subunit> query = _db.Subunits.AsNoTracking().Where(s => s.Lft >= 1);
        if (depth != null)
        {
            var maxLevel = (ushort)Math.Min(depth.Value, ushort.MaxValue);
            query = query.Where(s => s.Level <= maxLevel);
        }
        var rows = await query.OrderBy(s => s.Lft).ToListAsync(ct);
        return rows.Select(ToView).ToList();
    }

    public async Task<SubunitView> GetAsync(int id, CancellationToken ct = default)
    {
        var s = await _db.Subunits.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (s == null)
        {
            throw new NotFoundApiException();
        }
        return ToView(s);
    }

    public async Task<SubunitView> AddAsync(int parentId, SubunitInput input, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        await LockTreeAsync(ct);

        var parent = await _db.Subunits.AsNoTracking().FirstOrDefaultAsync(s => s.Id == parentId, ct);
        if (parent == null)
        {
            throw new NotFoundApiException();
        }
        await ValidateAsync(input, null, ct);

        var r = parent.Rgt ?? 0;
        if (r + 2 > ushort.MaxValue)
        {
            throw new BadRequestApiException("The organization structure is too large");
        }

        // new unit = last child of the parent: open a gap of 2 at the parent's right edge
        await _db.Database.ExecuteSqlInterpolatedAsync($"UPDATE ohrm_subunit SET rgt = rgt + 2 WHERE rgt >= {(int)r}", ct);
        await _db.Database.ExecuteSqlInterpolatedAsync($"UPDATE ohrm_subunit SET lft = lft + 2 WHERE lft > {(int)r}", ct);

        var node = new Subunit
        {
            Name = input.Name!.Trim(),
            UnitId = input.UnitId,
            Description = input.Description,
            Lft = r,
            Rgt = (ushort)(r + 1),
            Level = (ushort)((parent.Level ?? 0) + 1),
        };
        _db.Subunits.Add(node);
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return ToView(node);
    }

    public async Task<SubunitView> UpdateAsync(int id, SubunitInput input, CancellationToken ct = default)
    {
        var subunit = await _db.Subunits.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (subunit == null)
        {
            throw new NotFoundApiException();
        }
        await ValidateAsync(input, id, ct);
        subunit.Name = input.Name!.Trim();
        subunit.UnitId = input.UnitId;
        subunit.Description = input.Description;
        await _db.SaveChangesAsync(ct);
        return ToView(subunit);
    }

    /// <summary>Deletes the unit and all its descendants; returns the unit as it was.</summary>
    public async Task<SubunitView> DeleteAsync(int id, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        await LockTreeAsync(ct);

        var subunit = await _db.Subunits.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, ct);
        if (subunit == null)
        {
            throw new NotFoundApiException();
        }
        if ((subunit.Level ?? 0) == 0)
        {
            // the PHP rule is `id > 1`; the real intent is "never the top of the organization structure"
            throw new InvalidParamApiException("id", "The top of the organization structure cannot be deleted");
        }

        var a = (int)(subunit.Lft ?? 0);
        var b = (int)(subunit.Rgt ?? 0);
        var width = b - a + 1;
        await _db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM ohrm_subunit WHERE lft >= {a} AND rgt <= {b}", ct);
        await _db.Database.ExecuteSqlInterpolatedAsync($"UPDATE ohrm_subunit SET lft = lft - {width} WHERE lft > {b}", ct);
        await _db.Database.ExecuteSqlInterpolatedAsync($"UPDATE ohrm_subunit SET rgt = rgt - {width} WHERE rgt > {b}", ct);
        await tx.CommitAsync(ct);
        return ToView(subunit);
    }

    // Serializes tree modifications: concurrent inserts would otherwise read the same rgt and corrupt the numbering.
    private async Task LockTreeAsync(CancellationToken ct)
    {
        // Executed as a statement (the result is not needed): the row lock is held until the surrounding transaction ends.
        await _db.Database.ExecuteSqlRawAsync("SELECT id FROM ohrm_subunit WHERE level = 0 FOR UPDATE", ct);
    }

    private async Task ValidateAsync(SubunitInput input, int? ignoreId, CancellationToken ct)
    {
        var errors = new FieldErrors();
        errors.RequireString("name", input.Name, NameMaxLength);
        errors.OptionalString("unitId", input.UnitId, UnitIdMaxLength);
        errors.OptionalString("description", input.Description, DescriptionMaxLength);
        errors.ThrowIfAny();

        var name = input.Name!.Trim();
        var duplicate = await _db.Subunits.AnyAsync(s => s.Name == name && (ignoreId == null || s.Id != ignoreId), ct);
        if (duplicate)
        {
            errors.Add("name", "Already exists");
            errors.ThrowIfAny();
        }
    }
}
