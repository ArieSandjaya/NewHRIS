using Microsoft.EntityFrameworkCore;
using Ohrm.Domain;
using Ohrm.Domain.Entities;

namespace Ohrm.Core.Leave;

/// <summary>LeaveConfigurationService (keys of hs_hr_config used by the leave module), following OrangeHRM 5.9.1.</summary>
public sealed class LeaveConfigurationService
{
    public const string KeyEntitlementConsumptionStrategy = "leave.entitlement_consumption_algorithm";
    public const string KeyWorkScheduleImplementation = "leave.work_schedule_implementation";
    public const string KeyIncludePendingLeaveInBalance = "leave.include_pending_leave_in_balance";
    public const string KeyLeavePeriodStatus = "leave.leavePeriodStatus";
    public const string KeyLeavePeriodDefined = "leave_period_defined";

    private readonly OhrmDbContext _db;

    public LeaveConfigurationService(OhrmDbContext db)
    {
        _db = db;
    }

    private async Task<string?> GetAsync(string key, CancellationToken ct)
    {
        return (await _db.Configs.AsNoTracking().FirstOrDefaultAsync(c => c.Name == key, ct))?.Value;
    }

    private async Task SetAsync(string key, string value, CancellationToken ct)
    {
        var row = await _db.Configs.FirstOrDefaultAsync(c => c.Name == key, ct);
        if (row == null)
        {
            _db.Configs.Add(new Config { Name = key, Value = value });
        }
        else
        {
            row.Value = value;
        }
        await _db.SaveChangesAsync(ct);
    }

    public async Task<string> GetLeaveEntitlementConsumptionStrategyAsync(CancellationToken ct = default) => await GetAsync(KeyEntitlementConsumptionStrategy, ct) ?? string.Empty;

    public async Task<string> GetWorkScheduleImplementationAsync(CancellationToken ct = default) => await GetAsync(KeyWorkScheduleImplementation, ct) ?? string.Empty;

    /// <summary>Everything except the value "0" counts as "include" (also when the key is missing).</summary>
    public async Task<bool> IncludePendingLeaveInBalanceAsync(CancellationToken ct = default) => await GetAsync(KeyIncludePendingLeaveInBalance, ct) != "0";

    public async Task<int> GetLeavePeriodStatusAsync(CancellationToken ct = default) => int.TryParse(await GetAsync(KeyLeavePeriodStatus, ct), out var v) ? v : 0;

    public Task SetLeavePeriodStatusAsync(int value, CancellationToken ct = default) => SetAsync(KeyLeavePeriodStatus, value.ToString(System.Globalization.CultureInfo.InvariantCulture), ct);

    public Task SetLeavePeriodDefinedAsync(bool value, CancellationToken ct = default) => SetAsync(KeyLeavePeriodDefined, value ? "Yes" : "No", ct);

    public async Task<bool> IsLeavePeriodDefinedAsync(CancellationToken ct = default) => await GetAsync(KeyLeavePeriodDefined, ct) == "Yes";
}
