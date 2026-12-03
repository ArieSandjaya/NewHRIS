using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>hs_hr_emp_skill</c> (Pim module).</summary>
public class EmployeeSkill
{
    public decimal? YearsOfExp { get; set; }
    public string Comments { get; set; } = string.Empty;
    public int EmpNumber { get; set; }
    public int SkillId { get; set; }
    public Employee Employee { get; set; } = null!;
    public Skill Skill { get; set; } = null!;
}
