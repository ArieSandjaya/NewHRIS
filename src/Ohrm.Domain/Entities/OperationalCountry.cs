using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_operational_country</c> (Admin module).</summary>
public class OperationalCountry
{
    public uint Id { get; set; }
    public string? CountryCode { get; set; }
    public Country? Country { get; set; }
}
