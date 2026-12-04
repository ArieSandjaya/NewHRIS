using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Ohrm.Core.Api;
using Ohrm.Domain;
using Ohrm.Domain.Entities;

namespace Ohrm.Core.Admin;

/// <summary>Pure helpers for shift times: "HH:mm" text, and the hours between two times (rounded to 2 decimals, as the column is decimal(4,2)).</summary>
public static class WorkShiftTimes
{
    private static readonly string[] Formats = { @"hh\:mm", @"hh\:mm\:ss" };

    public static bool TryParse(string? text, out TimeSpan time)
    {
        time = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }
        return TimeSpan.TryParseExact(text.Trim(), Formats, CultureInfo.InvariantCulture, TimeSpanStyles.None, out time) && time < TimeSpan.FromHours(24);
    }

    public static decimal Hours(TimeSpan start, TimeSpan end)
    {
        return Math.Round((decimal)(end - start).TotalHours, 2, MidpointRounding.AwayFromZero);
    }

    public static string Format(TimeSpan time) => time.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
}

// ------------------------------------------------------------------------------------------------------------------------
// Work shifts. name <= 50 (unique), startTime/endTime "HH:mm" with end after start (overnight shifts are not supported),
// hoursPerDay is COMPUTED from the two times (the client value is ignored). empNumbers replaces the set of assigned employees;
// an employee that is newly added must exist and must not be terminated. Deleting a shift removes its assignments.
// ------------------------------------------------------------------------------------------------------------------------
public sealed record WorkShiftInput(string? Name, string? StartTime, string? EndTime, IReadOnlyList<int>? EmpNumbers);

public sealed record ShiftEmployee(int EmpNumber, string FirstName, string? MiddleName, string LastName);

public sealed record WorkShiftView(int Id, string Name, decimal HoursPerDay, string StartTime, string EndTime, IReadOnlyList<ShiftEmployee> Employees);

public sealed class WorkShiftService
{
    public const int NameMax = 50;
    public static readonly IReadOnlyCollection<string> SortFields = new[] { "name", "hoursPerDay" };

    private readonly OhrmDbContext _db;

    public WorkShiftService(OhrmDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<WorkShiftView>> ListAsync(ListQuery q, CancellationToken ct = default)
    {
        IQueryable<WorkShift> query = _db.WorkShifts.AsNoTracking();
        var total = await query.CountAsync(ct);
        if (q.SortField == "hoursPerDay")
        {
            query = q.Descending ? query.OrderByDescending(w => w.HoursPerDay) : query.OrderBy(w => w.HoursPerDay);
        }
        else
        {
            query = q.Descending ? query.OrderByDescending(w => w.Name) : query.OrderBy(w => w.Name);
        }
        query = query.Skip(q.Offset);
        if (!q.Unlimited)
        {
            query = query.Take(q.Limit);
        }
        var rows = await query.ToListAsync(ct);
        var ids = rows.Select(r => r.Id).ToList();
        var assigned = await _db.EmployeeWorkShifts.AsNoTracking().Include(e => e.Employee).Where(e => ids.Contains(e.WorkShiftId)).ToListAsync(ct);
        var byShift = assigned.GroupBy(a => a.WorkShiftId).ToDictionary(g => g.Key, g => g.ToList());
        var views = rows.Select(r => ToView(r, byShift.GetValueOrDefault(r.Id) ?? new List<EmployeeWorkShift>())).ToList();
        return new PagedResult<WorkShiftView>(views, total);
    }

    public async Task<WorkShiftView> GetAsync(int id, CancellationToken ct = default)
    {
        var row = await _db.WorkShifts.AsNoTracking().FirstOrDefaultAsync(w => w.Id == id, ct);
        if (row == null)
        {
            throw new NotFoundApiException();
        }
        var assigned = await _db.EmployeeWorkShifts.AsNoTracking().Include(e => e.Employee).Where(e => e.WorkShiftId == id).ToListAsync(ct);
        return ToView(row, assigned);
    }

    public async Task<WorkShiftView> CreateAsync(WorkShiftInput input, CancellationToken ct = default)
    {
        var (start, end) = await ValidateAsync(input, null, ct);
        var entity = new WorkShift { Name = input.Name!.Trim(), StartTime = start, EndTime = end, HoursPerDay = WorkShiftTimes.Hours(start, end) };
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        _db.WorkShifts.Add(entity);
        await _db.SaveChangesAsync(ct);
        await ReplaceEmployeesAsync(entity.Id, input.EmpNumbers, ct);
        await tx.CommitAsync(ct);
        return await GetAsync(entity.Id, ct);
    }

    public async Task<WorkShiftView> UpdateAsync(int id, WorkShiftInput input, CancellationToken ct = default)
    {
        var entity = await _db.WorkShifts.FirstOrDefaultAsync(w => w.Id == id, ct);
        if (entity == null)
        {
            throw new NotFoundApiException();
        }
        var (start, end) = await ValidateAsync(input, id, ct);
        entity.Name = input.Name!.Trim();
        entity.StartTime = start;
        entity.EndTime = end;
        entity.HoursPerDay = WorkShiftTimes.Hours(start, end);
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        await _db.SaveChangesAsync(ct);
        if (input.EmpNumbers != null)
        {
            await ReplaceEmployeesAsync(id, input.EmpNumbers, ct);
        }
        await tx.CommitAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task<IReadOnlyList<int>> DeleteAsync(IReadOnlyList<int> ids, CancellationToken ct = default)
    {
        var idList = ids.ToList();
        var rows = await _db.WorkShifts.Where(w => idList.Contains(w.Id)).ToListAsync(ct);
        if (rows.Count == 0)
        {
            throw new NotFoundApiException();
        }
        var assignments = await _db.EmployeeWorkShifts.Where(e => idList.Contains(e.WorkShiftId)).ToListAsync(ct);
        _db.EmployeeWorkShifts.RemoveRange(assignments);
        _db.WorkShifts.RemoveRange(rows);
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

    private async Task ReplaceEmployeesAsync(int shiftId, IReadOnlyList<int>? empNumbers, CancellationToken ct)
    {
        var wanted = (empNumbers ?? Array.Empty<int>()).Distinct().ToList();
        var current = await _db.EmployeeWorkShifts.Where(e => e.WorkShiftId == shiftId).ToListAsync(ct);
        var currentNumbers = current.Select(c => c.EmpNumber).ToHashSet();

        var toAdd = wanted.Where(n => !currentNumbers.Contains(n)).ToList();
        if (toAdd.Count > 0)
        {
            var valid = await _db.Employees.Where(e => toAdd.Contains(e.EmpNumber) && e.TerminationId == null).Select(e => e.EmpNumber).ToListAsync(ct);
            var invalid = toAdd.Except(valid).ToList();
            if (invalid.Count > 0)
            {
                throw new InvalidParamApiException("empNumbers", "Invalid employee: " + string.Join(", ", invalid));
            }
            foreach (var n in toAdd)
            {
                _db.EmployeeWorkShifts.Add(new EmployeeWorkShift { WorkShiftId = shiftId, EmpNumber = n });
            }
        }
        _db.EmployeeWorkShifts.RemoveRange(current.Where(c => !wanted.Contains(c.EmpNumber)));
        await _db.SaveChangesAsync(ct);
    }

    private async Task<(TimeSpan Start, TimeSpan End)> ValidateAsync(WorkShiftInput input, int? ignoreId, CancellationToken ct)
    {
        var errors = new FieldErrors();
        errors.RequireString("name", input.Name, NameMax);
        var okStart = WorkShiftTimes.TryParse(input.StartTime, out var start);
        var okEnd = WorkShiftTimes.TryParse(input.EndTime, out var end);
        if (!okStart)
        {
            errors.Add("startTime", "Should be a time in HH:mm format");
        }
        if (!okEnd)
        {
            errors.Add("endTime", "Should be a time in HH:mm format");
        }
        if (okStart && okEnd && end <= start)
        {
            errors.Add("endTime", "Should be after the start time");
        }
        if (input.EmpNumbers != null && input.EmpNumbers.Any(n => n <= 0))
        {
            errors.Add("empNumbers", "Invalid");
        }
        errors.ThrowIfAny();

        var name = input.Name!.Trim();
        if (await _db.WorkShifts.AnyAsync(w => w.Name == name && (ignoreId == null || w.Id != ignoreId), ct))
        {
            errors.Add("name", "Already exists");
            errors.ThrowIfAny();
        }
        return (start, end);
    }

    private static WorkShiftView ToView(WorkShift w, IReadOnlyList<EmployeeWorkShift> assigned)
    {
        var employees = assigned
            .Select(a => new ShiftEmployee(a.EmpNumber, a.Employee.FirstName, a.Employee.MiddleName, a.Employee.LastName))
            .OrderBy(e => e.LastName).ThenBy(e => e.FirstName).ToList();
        return new WorkShiftView(w.Id, w.Name, w.HoursPerDay, WorkShiftTimes.Format(w.StartTime), WorkShiftTimes.Format(w.EndTime), employees);
    }
}
