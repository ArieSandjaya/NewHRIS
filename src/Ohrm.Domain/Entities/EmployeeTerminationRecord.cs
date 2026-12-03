using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_emp_termination</c> (Pim module).</summary>
public class EmployeeTerminationRecord
{
    public int Id { get; set; }
    public DateTime Date { get; set; }
    public string? Note { get; set; }
    public int? ReasonId { get; set; }
    public int? EmpNumber { get; set; }
    public TerminationReason? TerminationReason { get; set; }
    public Employee? Employee { get; set; }
}
