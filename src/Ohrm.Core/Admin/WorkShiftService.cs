using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Ohrm.Core.Api;
using Ohrm.Domain;
using Ohrm.Domain.Entities;

namespace Ohrm.Core.Admin;

/// <summary>Pure helpers for shift times and hours per day.</summary>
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

    /// <summary>hoursPerDay as sent by the client (a string such as "8.00"); the column is decimal(4,2), so it must be above 0 and below 100.</summary>
    public static bool TryParseHours(string? text, out decimal hours)
    {
        hours = 0;
        return !string.IsNullOrWhiteSpace(text)
            && decimal.TryParse(text.Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out hours)
            && hours > 0 && hours < 100;
    }

    public static string Format(TimeSpan time) => time.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
}

// ------------------------------------------------------------------------------------------------------------------------
// Work shifts, following OrangeHRM 5.9.1 WorkShiftAPI: name required <= 50 and unique; hoursPerDay is REQUIRED and sent by the client
// (not computed); startTime/endTime are times with end after start; empNumbers (optional) is the full set of assigned employees on
// update. Only the single-record GET lists the employees; the collection does not. Sortable by workShift.name only.
// Deleting a shift removes its assignments.
// ------------------------------------------------------------------------------------------------------------------------
public sealed record WorkShiftInput(string? Name, string? HoursPerDay, string? StartTime, string? EndTime, IReadOnlyList<int>? EmpNumbers);

public sealed record ShiftEmployee(int EmpNumber, string LastName, string FirstName, string? MiddleName, string? EmployeeId, int? TerminationId);

public sealed record WorkShiftView(int Id, string Name, decimal HoursPerDay, string StartTime, string EndTime);

public sealed record WorkShiftDetailedView(int Id, string Name, decimal HoursPerDay, string StartTime, string EndTime, IReadOnlyList<ShiftEmployee> Employees);

public sealed class WorkShiftService
{
    public const int NameMax = 50;
    public static readonly IReadOnlyCollection<string> SortFields = new[] { "workShift.name" };

    private readonly OhrmDbContext _db;

    public WorkShiftService(OhrmDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<WorkShiftView>> ListAsync(ListQuery q, CancellationToken ct = default)
    {
        IQueryable<WorkShift> query = _db.WorkShifts.AsNoTracking();
        var total = await query.CountAsync(ct);
        query = q.Descending ? query.OrderByDescending(w => w.Name) : query.OrderBy(w => w.Name);
        query = query.Skip(q.Offset);
        if (!q.Unlimited)
        {
            query = query.Take(q.Limit);
        }
        var rows = await query.ToListAsync(ct);
        return new PagedResult<WorkShiftView>(rows.Select(ToView).ToList(), total);
    }

    public async Task<WorkShiftDetailedView> GetAsync(int id, CancellationToken ct = default)
    {
        var row = await _db.WorkShifts.AsNoTracking().FirstOrDefaultAsync(w => w.Id == id, ct);
        if (row == null)
        {
            throw new NotFoundApiException();
        }
        var assigned = await _db.EmployeeWorkShifts.AsNoTracking().Include(e => e.Employee).Where(e => e.WorkShiftId == id).ToListAsync(ct);
        var employees = assigned
            .Select(a => new ShiftEmployee(a.EmpNumber, a.Employee.LastName, a.Employee.FirstName, a.Employee.MiddleName, a.Employee.EmployeeId, a.Employee.TerminationId))
            .OrderBy(e => e.LastName).ThenBy(e => e.FirstName).ToList();
        return new WorkShiftDetailedView(row.Id, row.Name, row.HoursPerDay, WorkShiftTimes.Format(row.StartTime), WorkShiftTimes.Format(row.EndTime), employees);
    }

    public async Task<WorkShiftDetailedView> CreateAsync(WorkShiftInput input, CancellationToken ct = default)
    {
        var (start, end, hours) = await ValidateAsync(input, null, ct);
        var entity = new WorkShift { Name = input.Name!.Trim(), StartTime = start, EndTime = end, HoursPerDay = hours };
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        _db.WorkShifts.Add(entity);
        await _db.SaveChangesAsync(ct);
        await ReplaceEmployeesAsync(entity.Id, input.EmpNumbers, ct);
        await tx.CommitAsync(ct);
        return await GetAsync(entity.Id, ct);
    }

    public async Task<WorkShiftDetailedView> UpdateAsync(int id, WorkShiftInput input, CancellationToken ct = default)
    {
        var entity = await _db.WorkShifts.FirstOrDefaultAsync(w => w.Id == id, ct);
        if (entity == null)
        {
            throw new NotFoundApiException();
        }
        var (start, end, hours) = await ValidateAsync(input, id, ct);
        entity.Name = input.Name!.Trim();
        entity.StartTime = start;
        entity.EndTime = end;
        entity.HoursPerDay = hours;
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
            var valid = await _db.Employees.Where(e => toAdd.Contains(e.EmpNumber) && e.PurgedAt == null).Select(e => e.EmpNumber).ToListAsync(ct);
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

    private async Task<(TimeSpan Start, TimeSpan End, decimal Hours)> ValidateAsync(WorkShiftInput input, int? ignoreId, CancellationToken ct)
    {
        var errors = new FieldErrors();
        errors.RequireString("name", input.Name, NameMax);
        if (!WorkShiftTimes.TryParseHours(input.HoursPerDay, out var hours))
        {
            errors.Add("hoursPerDay", "Should be a number above 0 and below 100");
        }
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
        return (start, end, hours);
    }

    private static WorkShiftView ToView(WorkShift w)
    {
        return new WorkShiftView(w.Id, w.Name, w.HoursPerDay, WorkShiftTimes.Format(w.StartTime), WorkShiftTimes.Format(w.EndTime));
    }
}
