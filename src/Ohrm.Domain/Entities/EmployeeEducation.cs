using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_emp_education</c> (Pim module).</summary>
public class EmployeeEducation
{
    public int Id { get; set; }
    public string? Institute { get; set; }
    public string? Major { get; set; }
    public decimal? Year { get; set; }
    public string? Score { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public int EmpNumber { get; set; }
    public int EducationId { get; set; }
    public Employee Employee { get; set; } = null!;
    public Education Education { get; set; } = null!;
}
