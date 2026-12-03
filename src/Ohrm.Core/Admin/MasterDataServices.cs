using Microsoft.EntityFrameworkCore;
using Ohrm.Core.Api;
using Ohrm.Domain;
using Ohrm.Domain.Entities;

namespace Ohrm.Core.Admin;

// ------------------------------------------------------------------------------------------------------------------------
// Job titles. Rules from JobTitleAPI/JobTitleDao: title <= 100, description <= 400, note <= 400; the title is unique among
// titles that are NOT deleted (a deleted title's name can be reused); deleting is SOFT (is_deleted = 1); bulk delete takes
// ids, ignores ids that do not exist or are already deleted, and fails with 404 when none is left.
// Not yet ported: job specification file attachments.
// ------------------------------------------------------------------------------------------------------------------------
public sealed record JobTitleInput(string? Title, string? Description, string? Note);

public sealed record JobTitleView(int Id, string Title, string? Description, string? Note, bool IsDeleted);

public sealed class JobTitleService
{
    public const int TitleMax = 100;
    public const int DescriptionMax = 400;
    public const int NoteMax = 400;

    public static readonly IReadOnlyCollection<string> SortFields = new[] { "title", "description" };

    private readonly OhrmDbContext _db;

    public JobTitleService(OhrmDbContext db)
    {
        _db = db;
    }

    private static JobTitleView ToView(JobTitle j)
    {
        return new JobTitleView(j.Id, j.JobTitleName, j.JobDescription, j.Note, j.IsDeleted == true);
    }

    public async Task<PagedResult<JobTitleView>> ListAsync(ListQuery q, CancellationToken ct = default)
    {
        IQueryable<JobTitle> query = _db.JobTitles.AsNoTracking().Where(j => j.IsDeleted == false);
        var total = await query.CountAsync(ct);

        if (q.SortField == "description")
        {
            query = q.Descending ? query.OrderByDescending(j => j.JobDescription) : query.OrderBy(j => j.JobDescription);
        }
        else
        {
            query = q.Descending ? query.OrderByDescending(j => j.JobTitleName) : query.OrderBy(j => j.JobTitleName);
        }
        query = query.Skip(q.Offset);
        if (!q.Unlimited)
        {
            query = query.Take(q.Limit);
        }
        var rows = await query.ToListAsync(ct);
        return new PagedResult<JobTitleView>(rows.Select(ToView).ToList(), total);
    }

    public async Task<JobTitleView> GetAsync(int id, CancellationToken ct = default)
    {
        var row = await _db.JobTitles.AsNoTracking().FirstOrDefaultAsync(j => j.Id == id, ct);
        if (row == null)
        {
            throw new NotFoundApiException();
        }
        return ToView(row);
    }

    public async Task<JobTitleView> CreateAsync(JobTitleInput input, CancellationToken ct = default)
    {
        await ValidateAsync(input, null, ct);
        var entity = new JobTitle
        {
            JobTitleName = input.Title!.Trim(),
            JobDescription = input.Description,
            Note = input.Note,
            IsDeleted = false,
        };
        _db.JobTitles.Add(entity);
        await _db.SaveChangesAsync(ct);
        return ToView(entity);
    }

    public async Task<JobTitleView> UpdateAsync(int id, JobTitleInput input, CancellationToken ct = default)
    {
        var entity = await _db.JobTitles.FirstOrDefaultAsync(j => j.Id == id, ct);
        if (entity == null)
        {
            throw new NotFoundApiException();
        }
        await ValidateAsync(input, id, ct);
        entity.JobTitleName = input.Title!.Trim();
        entity.JobDescription = input.Description;
        entity.Note = input.Note;
        await _db.SaveChangesAsync(ct);
        return ToView(entity);
    }

    /// <summary>Soft-deletes the given titles; returns the ids that were actually deleted.</summary>
    public async Task<IReadOnlyList<int>> DeleteAsync(IReadOnlyList<int> ids, CancellationToken ct = default)
    {
        var idList = ids.ToList();
        var rows = await _db.JobTitles.Where(j => idList.Contains(j.Id) && j.IsDeleted == false).ToListAsync(ct);
        if (rows.Count == 0)
        {
            throw new NotFoundApiException();
        }
        foreach (var row in rows)
        {
            row.IsDeleted = true;
        }
        await _db.SaveChangesAsync(ct);
        return rows.Select(r => r.Id).ToList();
    }

    private async Task ValidateAsync(JobTitleInput input, int? ignoreId, CancellationToken ct)
    {
        var errors = new FieldErrors();
        errors.RequireString("title", input.Title, TitleMax);
        errors.OptionalString("description", input.Description, DescriptionMax);
        errors.OptionalString("note", input.Note, NoteMax);
        errors.ThrowIfAny();

        var title = input.Title!.Trim();
        // deleted titles are ignored (EntityUniquePropertyOption ignoreValues isDeleted = true); NULL counts as "not deleted"
        var duplicate = await _db.JobTitles.AnyAsync(j => j.JobTitleName == title && j.IsDeleted != true && (ignoreId == null || j.Id != ignoreId), ct);
        if (duplicate)
        {
            errors.Add("title", "Already exists");
            errors.ThrowIfAny();
        }
    }
}

// ------------------------------------------------------------------------------------------------------------------------
// Employment statuses. name <= 50 and unique; bulk delete is a HARD delete (DB foreign keys decide what happens to employees).
// ------------------------------------------------------------------------------------------------------------------------
public sealed record NameInput(string? Name);

public sealed record NameView(int Id, string Name);

public sealed class EmploymentStatusService
{
    public const int NameMax = 50;
    public static readonly IReadOnlyCollection<string> SortFields = new[] { "name" };

    private readonly OhrmDbContext _db;

    public EmploymentStatusService(OhrmDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<NameView>> ListAsync(ListQuery q, CancellationToken ct = default)
    {
        IQueryable<EmploymentStatus> query = _db.EmploymentStatuses.AsNoTracking();
        var total = await query.CountAsync(ct);
        query = q.Descending ? query.OrderByDescending(e => e.Name) : query.OrderBy(e => e.Name);
        query = query.Skip(q.Offset);
        if (!q.Unlimited)
        {
            query = query.Take(q.Limit);
        }
        var rows = await query.ToListAsync(ct);
        return new PagedResult<NameView>(rows.Select(e => new NameView(e.Id, e.Name)).ToList(), total);
    }

    public async Task<NameView> GetAsync(int id, CancellationToken ct = default)
    {
        var row = await _db.EmploymentStatuses.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id, ct);
        if (row == null)
        {
            throw new NotFoundApiException();
        }
        return new NameView(row.Id, row.Name);
    }

    public async Task<NameView> CreateAsync(NameInput input, CancellationToken ct = default)
    {
        await ValidateAsync(input, null, ct);
        var entity = new EmploymentStatus { Name = input.Name!.Trim() };
        _db.EmploymentStatuses.Add(entity);
        await _db.SaveChangesAsync(ct);
        return new NameView(entity.Id, entity.Name);
    }

    public async Task<NameView> UpdateAsync(int id, NameInput input, CancellationToken ct = default)
    {
        var entity = await _db.EmploymentStatuses.FirstOrDefaultAsync(e => e.Id == id, ct);
        if (entity == null)
        {
            throw new NotFoundApiException();
        }
        await ValidateAsync(input, id, ct);
        entity.Name = input.Name!.Trim();
        await _db.SaveChangesAsync(ct);
        return new NameView(entity.Id, entity.Name);
    }

    public async Task<IReadOnlyList<int>> DeleteAsync(IReadOnlyList<int> ids, CancellationToken ct = default)
    {
        var idList = ids.ToList();
        var rows = await _db.EmploymentStatuses.Where(e => idList.Contains(e.Id)).ToListAsync(ct);
        if (rows.Count == 0)
        {
            throw new NotFoundApiException();
        }
        _db.EmploymentStatuses.RemoveRange(rows);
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

    private async Task ValidateAsync(NameInput input, int? ignoreId, CancellationToken ct)
    {
        var errors = new FieldErrors();
        errors.RequireString("name", input.Name, NameMax);
        errors.ThrowIfAny();

        var name = input.Name!.Trim();
        if (await _db.EmploymentStatuses.AnyAsync(e => e.Name == name && (ignoreId == null || e.Id != ignoreId), ct))
        {
            errors.Add("name", "Already exists");
            errors.ThrowIfAny();
        }
    }
}

// ------------------------------------------------------------------------------------------------------------------------
// Job categories. Same rules as employment statuses (the database column is nullable, the API requires a name).
// ------------------------------------------------------------------------------------------------------------------------
public sealed class JobCategoryService
{
    public const int NameMax = 50;
    public static readonly IReadOnlyCollection<string> SortFields = new[] { "name" };

    private readonly OhrmDbContext _db;

    public JobCategoryService(OhrmDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<NameView>> ListAsync(ListQuery q, CancellationToken ct = default)
    {
        IQueryable<JobCategory> query = _db.JobCategories.AsNoTracking();
        var total = await query.CountAsync(ct);
        query = q.Descending ? query.OrderByDescending(c => c.Name) : query.OrderBy(c => c.Name);
        query = query.Skip(q.Offset);
        if (!q.Unlimited)
        {
            query = query.Take(q.Limit);
        }
        var rows = await query.ToListAsync(ct);
        return new PagedResult<NameView>(rows.Select(c => new NameView(c.Id, c.Name ?? string.Empty)).ToList(), total);
    }

    public async Task<NameView> GetAsync(int id, CancellationToken ct = default)
    {
        var row = await _db.JobCategories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);
        if (row == null)
        {
            throw new NotFoundApiException();
        }
        return new NameView(row.Id, row.Name ?? string.Empty);
    }

    public async Task<NameView> CreateAsync(NameInput input, CancellationToken ct = default)
    {
        await ValidateAsync(input, null, ct);
        var entity = new JobCategory { Name = input.Name!.Trim() };
        _db.JobCategories.Add(entity);
        await _db.SaveChangesAsync(ct);
        return new NameView(entity.Id, entity.Name ?? string.Empty);
    }

    public async Task<NameView> UpdateAsync(int id, NameInput input, CancellationToken ct = default)
    {
        var entity = await _db.JobCategories.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (entity == null)
        {
            throw new NotFoundApiException();
        }
        await ValidateAsync(input, id, ct);
        entity.Name = input.Name!.Trim();
        await _db.SaveChangesAsync(ct);
        return new NameView(entity.Id, entity.Name ?? string.Empty);
    }

    public async Task<IReadOnlyList<int>> DeleteAsync(IReadOnlyList<int> ids, CancellationToken ct = default)
    {
        var idList = ids.ToList();
        var rows = await _db.JobCategories.Where(c => idList.Contains(c.Id)).ToListAsync(ct);
        if (rows.Count == 0)
        {
            throw new NotFoundApiException();
        }
        _db.JobCategories.RemoveRange(rows);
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

    private async Task ValidateAsync(NameInput input, int? ignoreId, CancellationToken ct)
    {
        var errors = new FieldErrors();
        errors.RequireString("name", input.Name, NameMax);
        errors.ThrowIfAny();

        var name = input.Name!.Trim();
        if (await _db.JobCategories.AnyAsync(c => c.Name == name && (ignoreId == null || c.Id != ignoreId), ct))
        {
            errors.Add("name", "Already exists");
            errors.ThrowIfAny();
        }
    }
}
