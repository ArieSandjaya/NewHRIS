using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_employee_event</c> (Pim module).</summary>
public class EmployeeEvent
{
    public int EventId { get; set; }
    public int EmpNumber { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Event { get; set; } = string.Empty;
    public string Note { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
}
