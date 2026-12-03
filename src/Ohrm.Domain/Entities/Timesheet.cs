using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_timesheet</c> (Time module).</summary>
public class Timesheet
{
    public long Id { get; set; }
    public string State { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
}
