using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>hs_hr_emp_language</c> (Pim module).</summary>
public class EmployeeLanguage
{
    public short Fluency { get; set; }
    public short? Competency { get; set; }
    public string? Comment { get; set; }
    public int EmpNumber { get; set; }
    public int LangId { get; set; }
    public Employee Employee { get; set; } = null!;
    public Language Language { get; set; } = null!;
}
