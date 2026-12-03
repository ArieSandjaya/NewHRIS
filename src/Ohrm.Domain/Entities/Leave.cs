using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_leave</c> (Leave module).</summary>
public class Leave
{
    public int Id { get; set; }
    public DateTime? Date { get; set; }
    public decimal? LengthHours { get; set; }
    public decimal? LengthDays { get; set; }
    public short? Status { get; set; }
    public TimeSpan? StartTime { get; set; }
    public TimeSpan? EndTime { get; set; }
    public int DurationType { get; set; }
    public uint LeaveRequestId { get; set; }
    public uint LeaveTypeId { get; set; }
    public int EmpNumber { get; set; }
    public LeaveRequest LeaveRequest { get; set; } = null!;
    public LeaveType LeaveType { get; set; } = null!;
    public Employee Employee { get; set; } = null!;
}
