using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_leave_request</c> (Leave module).</summary>
public class LeaveRequest
{
    public uint Id { get; set; }
    public DateTime DateApplied { get; set; }
    public uint LeaveTypeId { get; set; }
    public int EmpNumber { get; set; }
    public LeaveType LeaveType { get; set; } = null!;
    public Employee Employee { get; set; } = null!;
}
