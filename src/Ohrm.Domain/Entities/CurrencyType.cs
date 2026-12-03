using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>hs_hr_currency_type</c> (Admin module).</summary>
public class CurrencyType
{
    public int Code { get; set; }
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}
