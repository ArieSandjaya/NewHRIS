using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_organization_gen_info</c> (Admin module).</summary>
public class Organization
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? TaxId { get; set; }
    public string? RegistrationNumber { get; set; }
    public string? Phone { get; set; }
    public string? Fax { get; set; }
    public string? Email { get; set; }
    public string? Country { get; set; }
    public string? Province { get; set; }
    public string? City { get; set; }
    public string? ZipCode { get; set; }
    public string? Street1 { get; set; }
    public string? Street2 { get; set; }
    public string? Note { get; set; }
}
