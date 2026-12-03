using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_leave_status</c> (Leave module).</summary>
public class LeaveStatus
{
    public int Id { get; set; }
    public short Status { get; set; }
    public string Name { get; set; } = string.Empty;
}
