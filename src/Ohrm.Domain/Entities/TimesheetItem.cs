using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_timesheet_item</c> (Time module).</summary>
public class TimesheetItem
{
    public long Id { get; set; }
    public DateTime Date { get; set; }
    public long? Duration { get; set; }
    public string? Comment { get; set; }
    public long TimesheetId { get; set; }
    public int ProjectId { get; set; }
    public int ActivityId { get; set; }
    public int EmployeeId { get; set; }
    public Timesheet Timesheet { get; set; } = null!;
    public Project Project { get; set; } = null!;
    public ProjectActivity ProjectActivity { get; set; } = null!;
    public Employee Employee { get; set; } = null!;
}
