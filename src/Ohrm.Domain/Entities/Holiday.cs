using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_holiday</c> (Leave module).</summary>
public class Holiday
{
    public uint Id { get; set; }
    public bool? Recurring { get; set; }
    public string? Name { get; set; }
    public DateTime? Date { get; set; }
    public uint? Length { get; set; }
    public uint? OperationalCountryId { get; set; }
    public OperationalCountry? OperationalCountry { get; set; }
}
