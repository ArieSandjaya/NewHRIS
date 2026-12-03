using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>hs_hr_country</c> (Admin module).</summary>
public class Country
{
    public string CountryCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string CountryName { get; set; } = string.Empty;
    public string? Iso3 { get; set; }
    public short? NumCode { get; set; }
}
