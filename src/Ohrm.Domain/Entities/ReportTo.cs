using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>hs_hr_emp_reportto</c> (Pim module).</summary>
public class ReportTo
{
    public int ErepSupEmpNumber { get; set; }
    public int ErepSubEmpNumber { get; set; }
    public int ErepReportingMode { get; set; }
    public Employee Supervisor { get; set; } = null!;
    public Employee Subordinate { get; set; } = null!;
    public ReportingMethod ReportingMethod { get; set; } = null!;
}
