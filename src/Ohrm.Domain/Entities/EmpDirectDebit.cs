using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>hs_hr_emp_directdebit</c> (Pim module).</summary>
public class EmpDirectDebit
{
    public int Id { get; set; }
    public int RoutingNumber { get; set; }
    public string Account { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string AccountType { get; set; } = string.Empty;
    public string TransactionType { get; set; } = string.Empty;
    public int SalaryId { get; set; }
    public EmployeeSalary Salary { get; set; } = null!;
}
