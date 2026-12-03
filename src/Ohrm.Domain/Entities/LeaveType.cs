using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_leave_type</c> (Leave module).</summary>
public class LeaveType
{
    public uint Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool Situational { get; set; }
    public bool Deleted { get; set; }
    public uint? OperationalCountryId { get; set; }
    public OperationalCountry? OperationalCountry { get; set; }
}
