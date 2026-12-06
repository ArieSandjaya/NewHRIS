using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Ohrm.Core.Api;
using Ohrm.Domain;
using Ohrm.Domain.Entities;

namespace Ohrm.Core.Leave;

public sealed record HolidayInput(string? Name, string? Date, bool? Recurring, int? Length);

public sealed record HolidayView(int Id, string Name, string Date, bool Recurring, int Length, string? LengthName);

/// <summary>Pure rules of the holiday calendar.</summary>
public static class HolidayRules
{
    public const int FullDay = 0;
    public const int HalfDay = 4;
    public static readonly int[] Lengths = { FullDay, HalfDay };

    public static string? LengthName(int length) => length == FullDay ? "Full Day" : length == HalfDay ? "Half Day" : null;

    /// <summary>
    /// HolidayService::getCalculatedHolidays. A recurring holiday is repeated in every year of the range (on its month and day) and kept
    /// when the date falls inside [from, to]; a one-off holiday is kept as it is (the caller has already filtered by date). The result is
    /// ordered by date, then by id.
    /// </summary>
    public static List<(int Id, string Name, DateTime Date, bool Recurring, int Length)> Expand(
        IEnumerable<(int Id, string Name, DateTime Date, bool Recurring, int Length)> holidays, DateTime from, DateTime to)
    {
        var results = new List<(int Id, string Name, DateTime Date, bool Recurring, int Length)>();
        foreach (var h in holidays)
        {
            if (h.Recurring)
            {
                for (var year = from.Year; year <= to.Year; year++)
                {
                    // "{year}-{m}-{d}" in PHP overflows for 29 February in a non-leap year (it becomes 1 March).
                    var date = new DateTime(year, h.Date.Month, 1).AddDays(h.Date.Day - 1);
                    if (date >= from && date <= to)
                    {
                        results.Add((h.Id, h.Name, date, true, h.Length));
                    }
                }
            }
            else
            {
                results.Add(h);
            }
        }
        return results.OrderBy(r => r.Date).ThenBy(r => r.Id).ToList();
    }
}

// ------------------------------------------------------------------------------------------------------------------------
// Holidays, following OrangeHRM 5.9.1 HolidayAPI/HolidayService/HolidayDao. List: fromDate and toDate (yyyy-MM-dd) are needed; the rows are the
// holidays dated inside the range OR any recurring holiday, which is then expanded per year and cut to the range; sorted by date, id; the page
// is a slice of that result (limit 0 = everything). Create/update: name required <= 200, date, recurring (bool) and length (0 full day, 4 half day).
// Delete is a real delete of the existing ids (404 when none).
// ------------------------------------------------------------------------------------------------------------------------
public sealed class HolidayService
{
    public const int NameMax = 200;
    public static readonly IReadOnlyCollection<string> SortFields = new[] { "holiday.date" };

    private readonly OhrmDbContext _db;

    public HolidayService(OhrmDbContext db)
    {
        _db = db;
    }

    private static HolidayView ToView(int id, string name, DateTime date, bool recurring, int length)
    {
        return new HolidayView(id, name, date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), recurring, length, HolidayRules.LengthName(length));
    }

    private static HolidayView ToView(Holiday h) => ToView((int)h.Id, h.Name ?? string.Empty, h.Date ?? default, h.Recurring == true, (int)(h.Length ?? 0));

    public async Task<PagedResult<HolidayView>> ListAsync(ListQuery q, string? fromDate, string? toDate, CancellationToken ct = default)
    {
        var errors = new FieldErrors();
        DateTime from = default, to = default;
        if (string.IsNullOrEmpty(fromDate))
        {
            errors.Add("fromDate", "Required");
        }
        else if (!TryParseDate(fromDate, out from))
        {
            errors.Add("fromDate", "Should be a date in yyyy-MM-dd format");
        }
        if (string.IsNullOrEmpty(toDate))
        {
            errors.Add("toDate", "Required");
        }
        else if (!TryParseDate(toDate, out to))
        {
            errors.Add("toDate", "Should be a date in yyyy-MM-dd format");
        }
        errors.ThrowIfAny();

        var rows = await _db.Holidays.AsNoTracking().Where(h => (h.Date >= from && h.Date <= to) || h.Recurring == true).ToListAsync(ct);
        var expanded = HolidayRules.Expand(rows.Select(h => ((int)h.Id, h.Name ?? string.Empty, h.Date ?? default, h.Recurring == true, (int)(h.Length ?? 0))), from, to);
        IEnumerable<(int Id, string Name, DateTime Date, bool Recurring, int Length)> page = expanded.Skip(q.Offset);
        if (!q.Unlimited)
        {
            page = page.Take(q.Limit);
        }
        return new PagedResult<HolidayView>(page.Select(h => ToView(h.Id, h.Name, h.Date, h.Recurring, h.Length)).ToList(), expanded.Count);
    }

    public async Task<HolidayView> GetAsync(int id, CancellationToken ct = default)
    {
        var row = await _db.Holidays.AsNoTracking().FirstOrDefaultAsync(h => h.Id == (uint)id, ct);
        return row == null ? throw new NotFoundApiException() : ToView(row);
    }

    public async Task<HolidayView> CreateAsync(HolidayInput input, CancellationToken ct = default)
    {
        var date = Validate(input);
        var entity = new Holiday { Name = input.Name, Date = date, Recurring = input.Recurring, Length = (uint)input.Length!.Value };
        _db.Holidays.Add(entity);
        await _db.SaveChangesAsync(ct);
        return ToView(entity);
    }

    public async Task<HolidayView> UpdateAsync(int id, HolidayInput input, CancellationToken ct = default)
    {
        var date = Validate(input);
        var entity = await _db.Holidays.FirstOrDefaultAsync(h => h.Id == (uint)id, ct);
        if (entity == null)
        {
            throw new NotFoundApiException();
        }
        entity.Name = input.Name;
        entity.Date = date;
        entity.Recurring = input.Recurring;
        entity.Length = (uint)input.Length!.Value;
        await _db.SaveChangesAsync(ct);
        return ToView(entity);
    }

    public async Task<IReadOnlyList<int>> DeleteAsync(IReadOnlyList<int> ids, CancellationToken ct = default)
    {
        var wanted = ids.Select(i => (uint)i).ToList();
        var rows = await _db.Holidays.Where(h => wanted.Contains(h.Id)).ToListAsync(ct);
        if (rows.Count == 0)
        {
            throw new NotFoundApiException();
        }
        _db.Holidays.RemoveRange(rows);
        await _db.SaveChangesAsync(ct);
        return rows.Select(r => (int)r.Id).ToList();
    }

    private static bool TryParseDate(string text, out DateTime date) => DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    private static DateTime Validate(HolidayInput input)
    {
        var errors = new FieldErrors();
        errors.RequireString("name", input.Name, NameMax);
        DateTime date = default;
        if (string.IsNullOrEmpty(input.Date))
        {
            errors.Add("date", "Required");
        }
        else if (!TryParseDate(input.Date, out date))
        {
            errors.Add("date", "Should be a date in yyyy-MM-dd format");
        }
        if (input.Recurring == null)
        {
            errors.Add("recurring", "Required");
        }
        if (input.Length == null || !HolidayRules.Lengths.Contains(input.Length.Value))
        {
            errors.Add("length", "Should be one of: " + string.Join(", ", HolidayRules.Lengths));
        }
        errors.ThrowIfAny();
        return date;
    }
}
