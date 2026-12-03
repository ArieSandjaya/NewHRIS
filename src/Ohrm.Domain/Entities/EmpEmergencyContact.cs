using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>hs_hr_emp_emergency_contacts</c> (Pim module).</summary>
public class EmpEmergencyContact
{
    public decimal SeqNo { get; set; }
    public string? Name { get; set; }
    public string? Relationship { get; set; }
    public string? HomePhone { get; set; }
    public string? MobilePhone { get; set; }
    public string? OfficePhone { get; set; }
    public int EmpNumber { get; set; }
    public Employee Employee { get; set; } = null!;
}
