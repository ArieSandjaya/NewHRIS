using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_leave_entitlement_type</c> (Leave module).</summary>
public class LeaveEntitlementType
{
    public uint Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool Editable { get; set; }
}
