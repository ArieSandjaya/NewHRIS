using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_leave_leave_entitlement</c> (Leave module).</summary>
public class LeaveLeaveEntitlement
{
    public int Id { get; set; }
    public decimal? LengthDays { get; set; }
    public int LeaveId { get; set; }
    public uint EntitlementId { get; set; }
    public Leave Leave { get; set; } = null!;
    public LeaveEntitlement Entitlement { get; set; } = null!;
}
