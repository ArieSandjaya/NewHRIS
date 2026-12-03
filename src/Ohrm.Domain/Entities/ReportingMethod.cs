using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_emp_reporting_method</c> (Pim module).</summary>
public class ReportingMethod
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
