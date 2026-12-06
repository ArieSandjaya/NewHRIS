using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Ohrm.Core.Api;
using Ohrm.Core.Authorization;
using Ohrm.Domain;
using Ohrm.Domain.Entities;

namespace Ohrm.Core.Leave;

public sealed record LeavePeriodInput(int? StartMonth, int? StartDay);

public sealed record LeavePeriodHistoryView(int StartMonth, int StartDay, string CreatedAt);

public sealed record LeavePeriodView(string StartDate, string EndDate);

public sealed record LeavePeriodHistoryResult(LeavePeriodHistoryView History, bool LeavePeriodDefined, LeavePeriodView? CurrentLeavePeriod);

public sealed record LeavePeriodListResult(IReadOnlyList<LeavePeriodView> Periods, bool LeavePeriodDefined, LeavePeriodView? CurrentLeavePeriod);

/// <summary>What has to happen to the entitlements when the start of the leave period changes (the entitlement strategy of the original, stage 5B).</summary>
public interface ILeavePeriodChangeHandler
{
    Task HandleLeavePeriodChangeAsync(LeavePeriod leavePeriodForToday, int oldStartMonth, int oldStartDay, int newStartMonth, int newStartDay, CancellationToken ct);
}

/// <summary>Used until the entitlement stage exists: nothing is adjusted.</summary>
public sealed class NoOpLeavePeriodChangeHandler : ILeavePeriodChangeHandler
{
    public Task HandleLeavePeriodChangeAsync(LeavePeriod leavePeriodForToday, int oldStartMonth, int oldStartDay, int newStartMonth, int newStartDay, CancellationToken ct) => Task.CompletedTask;
}

/// <summary>A leave period: both dates are at midnight, the end date is the last day of the period (Dto/LeavePeriod).</summary>
public sealed record LeavePeriod(DateTime StartDate, DateTime EndDate)
{
    public string YmdStartDate => StartDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public string YmdEndDate => EndDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}

public sealed record PeriodHistory(DateTime CreatedAt, int StartMonth, int StartDay);

/// <summary>Pure date logic of the leave period (LeavePeriodService), with the date arithmetic of PHP.</summary>
public static class LeavePeriodCalculator
{
    /// <summary>PHP "+1 year" keeps the day number and overflows when it does not exist (29 February becomes 1 March), unlike AddYears.</summary>
    public static DateTime PhpAddYear(DateTime date)
    {
        return new DateTime(date.Year + 1, date.Month, 1, date.Hour, date.Minute, date.Second).AddDays(date.Day - 1);
    }

    public static DateTime PhpSubYear(DateTime date)
    {
        return new DateTime(date.Year - 1, date.Month, 1, date.Hour, date.Minute, date.Second).AddDays(date.Day - 1);
    }

    /// <summary>"+1 year -1 day".</summary>
    private static DateTime YearLessOneDay(DateTime start) => PhpAddYear(start).AddDays(-1);

    public static IReadOnlyList<int> DaysOfMonth(int month, bool isLeapYear = false)
    {
        var last = month switch
        {
            1 or 3 or 5 or 7 or 8 or 10 or 12 => 31,
            4 or 6 or 9 or 11 => 30,
            2 => isLeapYear ? 29 : 28,
            _ => throw new ArgumentException("Invalid value passed for month", nameof(month)),
        };
        return Enumerable.Range(1, last).ToList();
    }

    /// <summary>
    /// getGeneratedLeavePeriodList: the periods from the first history entry up to <paramref name="endDate"/> (callers pass now + 1 year when no
    /// end is given). Every history entry created inside a projected period cuts that period short and starts a new cycle.
    /// </summary>
    public static List<LeavePeriod> Generate(IReadOnlyList<PeriodHistory> histories, DateTime endDate)
    {
        if (histories.Count == 0)
        {
            throw new InvalidOperationException("Leave Period Start Date Is Not Defined.");
        }
        var list = new List<LeavePeriod>();
        var first = histories[0];
        var startDate = new DateTime(first.CreatedAt.Year, first.StartMonth, first.StartDay);
        if (first.CreatedAt < startDate)
        {
            startDate = PhpSubYear(startDate);
        }
        var tempDate = startDate;
        var i = 0;
        while (tempDate <= endDate)
        {
            var projectedStart = i == 0 ? tempDate : tempDate.Date.AddDays(1);
            var projectedEnd = YearLessOneDay(projectedStart.Date);
            foreach (var h in histories)
            {
                var created = h.CreatedAt;
                if (projectedStart < created && created < projectedEnd)
                {
                    var newStart = new DateTime(created.Year, h.StartMonth, h.StartDay);
                    if (created < newStart)
                    {
                        newStart = PhpSubYear(newStart);
                    }
                    projectedEnd = YearLessOneDay(newStart);
                }
            }
            tempDate = projectedEnd;
            list.Add(new LeavePeriod(projectedStart, projectedEnd));
            i++;
        }
        return list;
    }

    /// <summary>getCurrentLeavePeriodByDate: the first period with start &lt;= date &lt;= end (the end date is midnight of the last day, as in PHP).</summary>
    public static LeavePeriod? ForDate(IEnumerable<LeavePeriod> periods, DateTime date)
    {
        return periods.FirstOrDefault(p => p.StartDate <= date && date <= p.EndDate);
    }
}

// ------------------------------------------------------------------------------------------------------------------------
// The leave period, following OrangeHRM 5.9.1 LeavePeriodAPI/Service/Dao. The setting is a history of (startMonth, startDay, createdAt) rows;
// the newest row is current. GET leave-period gives the current one (or 1 January, created now, when nothing is defined) and the meta
// leavePeriodDefined / currentLeavePeriod. PUT adds a history row: startMonth 1..12, startDay a positive day of that month (February
// allows 1..28 only, as in the original); the first PUT marks the period as defined and switches the leave menu items on; later ones hand over
// to the entitlement strategy (ILeavePeriodChangeHandler, stage 5B). GET leave-periods lists the generated periods up to one year from now.
// ------------------------------------------------------------------------------------------------------------------------
public sealed class LeavePeriodService
{
    private readonly OhrmDbContext _db;
    private readonly LeaveConfigurationService _config;
    private readonly MenuService _menu;
    private readonly ILeavePeriodChangeHandler _changeHandler;
    private readonly TimeProvider _clock;

    public LeavePeriodService(OhrmDbContext db, LeaveConfigurationService config, MenuService menu, ILeavePeriodChangeHandler changeHandler, TimeProvider? clock = null)
    {
        _db = db;
        _config = config;
        _menu = menu;
        _changeHandler = changeHandler;
        _clock = clock ?? TimeProvider.System;
    }

    private DateTime Now() => _clock.GetUtcNow().UtcDateTime;

    private static string FormatDate(DateTime d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private async Task<List<PeriodHistory>> HistoriesAsync(CancellationToken ct)
    {
        var rows = await _db.LeavePeriodHistories.AsNoTracking().OrderBy(h => h.CreatedAt).ThenBy(h => h.Id).ToListAsync(ct);
        return rows.Select(h => new PeriodHistory(h.CreatedAt, h.StartMonth, h.StartDay)).ToList();
    }

    public async Task<IReadOnlyList<LeavePeriod>> GetGeneratedLeavePeriodListAsync(DateTime? toDate = null, CancellationToken ct = default)
    {
        var histories = await HistoriesAsync(ct);
        if (histories.Count == 0)
        {
            throw new BadRequestApiException("Leave Period Start Date Is Not Defined.");
        }
        var end = toDate ?? LeavePeriodCalculator.PhpAddYear(Now());
        return LeavePeriodCalculator.Generate(histories, end);
    }

    public async Task<LeavePeriod?> GetCurrentLeavePeriodByDateAsync(DateTime date, CancellationToken ct = default)
    {
        return LeavePeriodCalculator.ForDate(await GetGeneratedLeavePeriodListAsync(null, ct), date);
    }

    public async Task<LeavePeriod?> GetCurrentLeavePeriodAsync(CancellationToken ct = default)
    {
        return await _config.IsLeavePeriodDefinedAsync(ct) ? await GetCurrentLeavePeriodByDateAsync(Now(), ct) : null;
    }

    /// <summary>The last day of the last generated period (getMaxAllowedLeavePeriodEndDate); null when no leave period is defined.</summary>
    public async Task<DateTime?> GetMaxAllowedLeavePeriodEndDateAsync(CancellationToken ct = default)
    {
        if (!await _config.IsLeavePeriodDefinedAsync(ct))
        {
            return null;
        }
        return (await GetGeneratedLeavePeriodListAsync(null, ct)).Last().EndDate;
    }

    private async Task<LeavePeriodView?> CurrentViewAsync(bool defined, CancellationToken ct)
    {
        if (!defined)
        {
            return null;
        }
        var current = await GetCurrentLeavePeriodAsync(ct);
        return current == null ? null : new LeavePeriodView(current.YmdStartDate, current.YmdEndDate);
    }

    public async Task<LeavePeriodHistoryResult> GetAsync(CancellationToken ct = default)
    {
        var defined = await _config.IsLeavePeriodDefinedAsync(ct);
        var row = await _db.LeavePeriodHistories.AsNoTracking().OrderByDescending(h => h.CreatedAt).ThenByDescending(h => h.Id).FirstOrDefaultAsync(ct);
        var view = defined && row != null
            ? new LeavePeriodHistoryView(row.StartMonth, row.StartDay, FormatDate(row.CreatedAt))
            : new LeavePeriodHistoryView(1, 1, FormatDate(Now()));
        return new LeavePeriodHistoryResult(view, defined, await CurrentViewAsync(defined, ct));
    }

    public async Task<LeavePeriodListResult> ListAsync(CancellationToken ct = default)
    {
        var defined = await _config.IsLeavePeriodDefinedAsync(ct);
        var periods = await GetGeneratedLeavePeriodListAsync(null, ct);
        return new LeavePeriodListResult(periods.Select(p => new LeavePeriodView(p.YmdStartDate, p.YmdEndDate)).ToList(), defined, await CurrentViewAsync(defined, ct));
    }

    public async Task<LeavePeriodHistoryResult> UpdateAsync(LeavePeriodInput input, CancellationToken ct = default)
    {
        var errors = new FieldErrors();
        if (input.StartMonth == null || input.StartMonth < 1 || input.StartMonth > 12)
        {
            errors.Add("startMonth", "Should be a month number from 1 to 12");
        }
        errors.ThrowIfAny();
        if (input.StartDay == null || input.StartDay <= 0 || !LeavePeriodCalculator.DaysOfMonth(input.StartMonth!.Value, false).Contains(input.StartDay.Value))
        {
            errors.Add("startDay", "Invalid");
        }
        errors.ThrowIfAny();

        var defined = await _config.IsLeavePeriodDefinedAsync(ct);
        var newHistory = new LeavePeriodHistory { StartMonth = input.StartMonth!.Value, StartDay = input.StartDay!.Value, CreatedAt = Now() };

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var current = await _db.LeavePeriodHistories.AsNoTracking().OrderByDescending(h => h.CreatedAt).ThenByDescending(h => h.Id).FirstOrDefaultAsync(ct);
        LeavePeriod? periodForToday = null;
        if (defined)
        {
            // The period of today is taken before the new row exists.
            periodForToday = await GetCurrentLeavePeriodByDateAsync(Now(), ct);
        }
        else
        {
            await _config.SetLeavePeriodDefinedAsync(true, ct);
        }
        _db.LeavePeriodHistories.Add(newHistory);
        await _db.SaveChangesAsync(ct);
        if (current != null && defined && periodForToday != null)
        {
            await _changeHandler.HandleLeavePeriodChangeAsync(periodForToday, current.StartMonth, current.StartDay, newHistory.StartMonth, newHistory.StartDay, ct);
        }
        await tx.CommitAsync(ct);

        if (!defined)
        {
            await _menu.EnableModuleMenuItemsAsync("leave", ct);
        }
        return new LeavePeriodHistoryResult(
            new LeavePeriodHistoryView(newHistory.StartMonth, newHistory.StartDay, FormatDate(newHistory.CreatedAt)),
            defined, await CurrentViewAsync(defined, ct));
    }
}
