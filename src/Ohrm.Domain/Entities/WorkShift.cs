using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_work_shift</c> (Admin module).</summary>
public class WorkShift
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal HoursPerDay { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
}
