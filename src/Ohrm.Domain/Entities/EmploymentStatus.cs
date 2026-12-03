using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_employment_status</c> (Admin module).</summary>
public class EmploymentStatus
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
