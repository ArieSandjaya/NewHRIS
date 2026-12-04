using Microsoft.EntityFrameworkCore;
using Ohrm.Core.Api;
using Ohrm.Domain;
using Ohrm.Domain.Entities;

namespace Ohrm.Core.Admin;

// ------------------------------------------------------------------------------------------------------------------------
// Simple "name only" master data: Education, License, Language, Membership, Nationality.
// Rules: name required, length limit = column length, unique (case-insensitive through the utf8mb4_unicode_ci collation),
// bulk delete is a HARD delete and fails with 400 when a foreign key says the record is in use.
// The queries use EF.Property so one implementation serves every entity with an integer Id and a string Name.
// NOTE: written from the OrangeHRM behaviour I know, NOT from a line-by-line reading of the PHP source (which was not available
// when this was written); see docs/findings.md section 6.
// ------------------------------------------------------------------------------------------------------------------------
public abstract class NamedService<T> where T : class, new()
{
    public static readonly IReadOnlyCollection<string> SortFields = new[] { "name", "id" };

    protected NamedService(OhrmDbContext db, int nameMax)
    {
        Db = db;
        NameMax = nameMax;
    }

    protected OhrmDbContext Db { get; }

    public int NameMax { get; }

    protected abstract int GetId(T entity);

    protected abstract string GetName(T entity);

    protected abstract void SetName(T entity, string name);

    private NameView ToView(T e) => new NameView(GetId(e), GetName(e));

    public async Task<PagedResult<NameView>> ListAsync(ListQuery q, CancellationToken ct = default)
    {
        IQueryable<T> query = Db.Set<T>().AsNoTracking();
        var total = await query.CountAsync(ct);

        if (q.SortField == "id")
        {
            query = q.Descending ? query.OrderByDescending(e => EF.Property<int>(e, "Id")) : query.OrderBy(e => EF.Property<int>(e, "Id"));
        }
        else
        {
            query = q.Descending ? query.OrderByDescending(e => EF.Property<string>(e, "Name")) : query.OrderBy(e => EF.Property<string>(e, "Name"));
        }
        query = query.Skip(q.Offset);
        if (!q.Unlimited)
        {
            query = query.Take(q.Limit);
        }
        var rows = await query.ToListAsync(ct);
        return new PagedResult<NameView>(rows.Select(ToView).ToList(), total);
    }

    public async Task<NameView> GetAsync(int id, CancellationToken ct = default)
    {
        var row = await Db.Set<T>().AsNoTracking().FirstOrDefaultAsync(e => EF.Property<int>(e, "Id") == id, ct);
        if (row == null)
        {
            throw new NotFoundApiException();
        }
        return ToView(row);
    }

    public async Task<NameView> CreateAsync(NameInput input, CancellationToken ct = default)
    {
        await ValidateAsync(input, null, ct);
        var entity = new T();
        SetName(entity, input.Name!.Trim());
        Db.Set<T>().Add(entity);
        await Db.SaveChangesAsync(ct);
        return ToView(entity);
    }

    public async Task<NameView> UpdateAsync(int id, NameInput input, CancellationToken ct = default)
    {
        var entity = await Db.Set<T>().FirstOrDefaultAsync(e => EF.Property<int>(e, "Id") == id, ct);
        if (entity == null)
        {
            throw new NotFoundApiException();
        }
        await ValidateAsync(input, id, ct);
        SetName(entity, input.Name!.Trim());
        await Db.SaveChangesAsync(ct);
        return ToView(entity);
    }

    public async Task<IReadOnlyList<int>> DeleteAsync(IReadOnlyList<int> ids, CancellationToken ct = default)
    {
        var idList = ids.ToList();
        var rows = await Db.Set<T>().Where(e => idList.Contains(EF.Property<int>(e, "Id"))).ToListAsync(ct);
        if (rows.Count == 0)
        {
            throw new NotFoundApiException();
        }
        Db.Set<T>().RemoveRange(rows);
        try
        {
            await Db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new BadRequestApiException("Cannot delete: the record is in use");
        }
        return rows.Select(GetId).ToList();
    }

    private async Task ValidateAsync(NameInput input, int? ignoreId, CancellationToken ct)
    {
        var errors = new FieldErrors();
        errors.RequireString("name", input.Name, NameMax);
        errors.ThrowIfAny();

        var name = input.Name!.Trim();
        var duplicate = await Db.Set<T>().AnyAsync(e => EF.Property<string>(e, "Name") == name && (ignoreId == null || EF.Property<int>(e, "Id") != ignoreId), ct);
        if (duplicate)
        {
            errors.Add("name", "Already exists");
            errors.ThrowIfAny();
        }
    }
}

public sealed class EducationService : NamedService<Education>
{
    public EducationService(OhrmDbContext db) : base(db, 100) { }
    protected override int GetId(Education e) => e.Id;
    protected override string GetName(Education e) => e.Name;
    protected override void SetName(Education e, string name) => e.Name = name;
}

public sealed class LicenseService : NamedService<License>
{
    public LicenseService(OhrmDbContext db) : base(db, 100) { }
    protected override int GetId(License e) => e.Id;
    protected override string GetName(License e) => e.Name;
    protected override void SetName(License e, string name) => e.Name = name;
}

public sealed class LanguageService : NamedService<Language>
{
    public LanguageService(OhrmDbContext db) : base(db, 120) { }
    protected override int GetId(Language e) => e.Id;
    protected override string GetName(Language e) => e.Name ?? string.Empty;
    protected override void SetName(Language e, string name) => e.Name = name;
}

public sealed class MembershipService : NamedService<Membership>
{
    public MembershipService(OhrmDbContext db) : base(db, 100) { }
    protected override int GetId(Membership e) => e.Id;
    protected override string GetName(Membership e) => e.Name;
    protected override void SetName(Membership e, string name) => e.Name = name;
}

public sealed class NationalityService : NamedService<Nationality>
{
    public NationalityService(OhrmDbContext db) : base(db, 100) { }
    protected override int GetId(Nationality e) => e.Id;
    protected override string GetName(Nationality e) => e.Name;
    protected override void SetName(Nationality e, string name) => e.Name = name;
}

// ------------------------------------------------------------------------------------------------------------------------
// Skills: name (<= 120, unique) and an optional description (<= 400).
// ------------------------------------------------------------------------------------------------------------------------
public sealed record SkillInput(string? Name, string? Description);

public sealed record SkillView(int Id, string Name, string? Description);

public sealed class SkillService
{
    public const int NameMax = 120;
    public const int DescriptionMax = 400;
    public static readonly IReadOnlyCollection<string> SortFields = new[] { "name", "description" };

    private readonly OhrmDbContext _db;

    public SkillService(OhrmDbContext db)
    {
        _db = db;
    }

    private static SkillView ToView(Skill s) => new SkillView(s.Id, s.Name ?? string.Empty, s.Description);

    public async Task<PagedResult<SkillView>> ListAsync(ListQuery q, CancellationToken ct = default)
    {
        IQueryable<Skill> query = _db.Skills.AsNoTracking();
        var total = await query.CountAsync(ct);
        if (q.SortField == "description")
        {
            query = q.Descending ? query.OrderByDescending(s => s.Description) : query.OrderBy(s => s.Description);
        }
        else
        {
            query = q.Descending ? query.OrderByDescending(s => s.Name) : query.OrderBy(s => s.Name);
        }
        query = query.Skip(q.Offset);
        if (!q.Unlimited)
        {
            query = query.Take(q.Limit);
        }
        var rows = await query.ToListAsync(ct);
        return new PagedResult<SkillView>(rows.Select(ToView).ToList(), total);
    }

    public async Task<SkillView> GetAsync(int id, CancellationToken ct = default)
    {
        var row = await _db.Skills.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, ct);
        if (row == null)
        {
            throw new NotFoundApiException();
        }
        return ToView(row);
    }

    public async Task<SkillView> CreateAsync(SkillInput input, CancellationToken ct = default)
    {
        await ValidateAsync(input, null, ct);
        var entity = new Skill { Name = input.Name!.Trim(), Description = input.Description };
        _db.Skills.Add(entity);
        await _db.SaveChangesAsync(ct);
        return ToView(entity);
    }

    public async Task<SkillView> UpdateAsync(int id, SkillInput input, CancellationToken ct = default)
    {
        var entity = await _db.Skills.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (entity == null)
        {
            throw new NotFoundApiException();
        }
        await ValidateAsync(input, id, ct);
        entity.Name = input.Name!.Trim();
        entity.Description = input.Description;
        await _db.SaveChangesAsync(ct);
        return ToView(entity);
    }

    public async Task<IReadOnlyList<int>> DeleteAsync(IReadOnlyList<int> ids, CancellationToken ct = default)
    {
        var idList = ids.ToList();
        var rows = await _db.Skills.Where(s => idList.Contains(s.Id)).ToListAsync(ct);
        if (rows.Count == 0)
        {
            throw new NotFoundApiException();
        }
        _db.Skills.RemoveRange(rows);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new BadRequestApiException("Cannot delete: the record is in use");
        }
        return rows.Select(r => r.Id).ToList();
    }

    private async Task ValidateAsync(SkillInput input, int? ignoreId, CancellationToken ct)
    {
        var errors = new FieldErrors();
        errors.RequireString("name", input.Name, NameMax);
        errors.OptionalString("description", input.Description, DescriptionMax);
        errors.ThrowIfAny();

        var name = input.Name!.Trim();
        if (await _db.Skills.AnyAsync(s => s.Name == name && (ignoreId == null || s.Id != ignoreId), ct))
        {
            errors.Add("name", "Already exists");
            errors.ThrowIfAny();
        }
    }
}
