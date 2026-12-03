using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_pay_grade_currency</c> (Admin module).</summary>
public class PayGradeCurrency
{
    public double? MinSalary { get; set; }
    public double? MaxSalary { get; set; }
    public int PayGradeId { get; set; }
    public string CurrencyId { get; set; } = string.Empty;
    public PayGrade PayGrade { get; set; } = null!;
    public CurrencyType CurrencyType { get; set; } = null!;
}
