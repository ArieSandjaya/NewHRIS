using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_location</c> (Admin module).</summary>
public class Location
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Province { get; set; }
    public string? City { get; set; }
    public string? Address { get; set; }
    public string? ZipCode { get; set; }
    public string? Phone { get; set; }
    public string? Fax { get; set; }
    public string? Note { get; set; }
    public string CountryCode { get; set; }
    public Country Country { get; set; } = null!;
}
