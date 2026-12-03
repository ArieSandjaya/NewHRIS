using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>hs_hr_province</c> (Admin module).</summary>
public class Province
{
    public int Id { get; set; }
    public string ProvinceName { get; set; } = string.Empty;
    public string ProvinceCode { get; set; } = string.Empty;
    public string CountryCode { get; set; } = string.Empty;
}
