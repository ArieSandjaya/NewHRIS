using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_employee_subscription</c> (Pim module).</summary>
public class EmployeeSubscription
{
    public uint Id { get; set; }
    public int EmployeeId { get; set; }
    public int Status { get; set; }
    public DateTime CreatedAt { get; set; }
}
