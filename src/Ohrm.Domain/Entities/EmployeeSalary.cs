using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>hs_hr_emp_basicsalary</c> (Pim module).</summary>
public class EmployeeSalary
{
    public int Id { get; set; }
    public string? Amount { get; set; }
    public string? SalaryName { get; set; }
    public string? Comment { get; set; }
    public int EmpNumber { get; set; }
    public int? SalGrdCode { get; set; }
    public string CurrencyId { get; set; }
    public string? PayperiodCode { get; set; }
    public Employee Employee { get; set; } = null!;
    public PayGrade? PayGrade { get; set; }
    public CurrencyType CurrencyType { get; set; } = null!;
    public PayPeriod? PayPeriod { get; set; }
}
