using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>hs_hr_payperiod</c> (Pim module).</summary>
public class PayPeriod
{
    public string Code { get; set; } = string.Empty;
    public string? Name { get; set; }
}
