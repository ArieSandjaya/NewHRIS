using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_timesheet_action_log</c> (Time module).</summary>
public class TimesheetActionLog
{
    public long Id { get; set; }
    public string? Action { get; set; }
    public string? Comment { get; set; }
    public DateTime Date { get; set; }
    public int? PerformedBy { get; set; }
    public long TimesheetId { get; set; }
    public User? PerformedUser { get; set; }
    public Timesheet Timesheet { get; set; } = null!;
}
