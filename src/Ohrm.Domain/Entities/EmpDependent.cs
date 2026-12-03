using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>hs_hr_emp_dependents</c> (Pim module).</summary>
public class EmpDependent
{
    public decimal SeqNo { get; set; }
    public string? Name { get; set; }
    public string? RelationshipType { get; set; }
    public string? Relationship { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public int EmpNumber { get; set; }
    public Employee Employee { get; set; } = null!;
}
