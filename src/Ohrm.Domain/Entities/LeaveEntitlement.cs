using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_leave_entitlement</c> (Leave module).</summary>
public class LeaveEntitlement
{
    public uint Id { get; set; }
    public decimal NoOfDays { get; set; }
    public decimal DaysUsed { get; set; }
    public DateTime FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public DateTime? CreditedDate { get; set; }
    public string? Note { get; set; }
    public bool Deleted { get; set; }
    public int EmpNumber { get; set; }
    public uint LeaveTypeId { get; set; }
    public uint EntitlementType { get; set; }
    public int? CreatedById { get; set; }
    public Employee Employee { get; set; } = null!;
    public LeaveType LeaveType { get; set; } = null!;
    public LeaveEntitlementType EntitlementTypeNav { get; set; } = null!;
    public User? CreatedBy { get; set; }
}
