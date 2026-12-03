using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_attendance_record</c> (Attendance module).</summary>
public class AttendanceRecord
{
    public long Id { get; set; }
    public DateTime? PunchInUtcTime { get; set; }
    public string? PunchInNote { get; set; }
    public string? PunchInTimeOffset { get; set; }
    public string? PunchInTimezoneName { get; set; }
    public DateTime? PunchInUserTime { get; set; }
    public DateTime? PunchOutUtcTime { get; set; }
    public string? PunchOutNote { get; set; }
    public string? PunchOutTimeOffset { get; set; }
    public string? PunchOutTimezoneName { get; set; }
    public DateTime? PunchOutUserTime { get; set; }
    public string State { get; set; } = string.Empty;
    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
}
