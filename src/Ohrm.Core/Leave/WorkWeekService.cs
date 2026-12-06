using Microsoft.EntityFrameworkCore;
using Ohrm.Core.Api;
using Ohrm.Domain;
using Ohrm.Domain.Entities;

namespace Ohrm.Core.Leave;

public sealed record WorkWeekInput(int? Monday, int? Tuesday, int? Wednesday, int? Thursday, int? Friday, int? Saturday, int? Sunday);

public sealed record WorkWeekView(int Monday, int Tuesday, int Wednesday, int Thursday, int Friday, int Saturday, int Sunday);

// ------------------------------------------------------------------------------------------------------------------------
// The work week, following OrangeHRM 5.9.1 WorkWeekAPI: a single record (id 1 in the route) with the length of each day: 0 full day,
// 4 half day, 8 non-working day. PUT needs all seven days. model=default returns monday..sunday, model=indexed returns the same
// values under the keys 1 (monday) .. 6 (saturday) and 0 (sunday).
// ------------------------------------------------------------------------------------------------------------------------
public sealed class WorkWeekService
{
    public const int FullDay = 0;
    public const int HalfDay = 4;
    public const int NonWorkingDay = 8;
    public static readonly int[] Lengths = { FullDay, HalfDay, NonWorkingDay };
    public const int DefaultId = 1;

    private readonly OhrmDbContext _db;

    public WorkWeekService(OhrmDbContext db)
    {
        _db = db;
    }

    public static WorkWeekView ToView(WorkWeek w) =>
        new WorkWeekView((int)w.Monday, (int)w.Tuesday, (int)w.Wednesday, (int)w.Thursday, (int)w.Friday, (int)w.Saturday, (int)w.Sunday);

    /// <summary>The "indexed" model: day-of-week numbers as keys (JavaScript style: Sunday is 0).</summary>
    public static IReadOnlyDictionary<string, int> ToIndexed(WorkWeekView v) => new Dictionary<string, int>
    {
        ["1"] = v.Monday, ["2"] = v.Tuesday, ["3"] = v.Wednesday, ["4"] = v.Thursday, ["5"] = v.Friday, ["6"] = v.Saturday, ["0"] = v.Sunday,
    };

    public async Task<WorkWeekView> GetAsync(CancellationToken ct = default)
    {
        var row = await _db.WorkWeeks.AsNoTracking().FirstOrDefaultAsync(w => w.Id == DefaultId, ct);
        return row == null ? throw new NotFoundApiException() : ToView(row);
    }

    public async Task<WorkWeekView> UpdateAsync(WorkWeekInput i, CancellationToken ct = default)
    {
        var errors = new FieldErrors();
        foreach (var (field, value) in new[]
        {
            ("monday", i.Monday), ("tuesday", i.Tuesday), ("wednesday", i.Wednesday), ("thursday", i.Thursday),
            ("friday", i.Friday), ("saturday", i.Saturday), ("sunday", i.Sunday),
        })
        {
            if (value == null || !Lengths.Contains(value.Value))
            {
                errors.Add(field, "Should be one of: " + string.Join(", ", Lengths));
            }
        }
        errors.ThrowIfAny();

        var row = await _db.WorkWeeks.FirstOrDefaultAsync(w => w.Id == DefaultId, ct);
        if (row == null)
        {
            throw new NotFoundApiException();
        }
        row.Monday = (uint)i.Monday!.Value;
        row.Tuesday = (uint)i.Tuesday!.Value;
        row.Wednesday = (uint)i.Wednesday!.Value;
        row.Thursday = (uint)i.Thursday!.Value;
        row.Friday = (uint)i.Friday!.Value;
        row.Saturday = (uint)i.Saturday!.Value;
        row.Sunday = (uint)i.Sunday!.Value;
        await _db.SaveChangesAsync(ct);
        return ToView(row);
    }
}
