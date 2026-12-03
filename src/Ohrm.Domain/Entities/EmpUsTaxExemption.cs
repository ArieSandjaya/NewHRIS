using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>hs_hr_emp_us_tax</c> (Pim module).</summary>
public class EmpUsTaxExemption
{
    public string? FederalStatus { get; set; }
    public int? FederalExemptions { get; set; }
    public string? State { get; set; }
    public string? StateStatus { get; set; }
    public int? StateExemptions { get; set; }
    public string? UnemploymentState { get; set; }
    public string? WorkState { get; set; }
    public int EmpNumber { get; set; }
    public Employee Employee { get; set; } = null!;
}
