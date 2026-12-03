using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>hs_hr_emp_work_experience</c> (Pim module).</summary>
public class EmpWorkExperience
{
    public decimal SeqNo { get; set; }
    public string? Employer { get; set; }
    public string? JobTitle { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string? Comments { get; set; }
    public int? Internal { get; set; }
    public int EmpNumber { get; set; }
    public Employee Employee { get; set; } = null!;
}
