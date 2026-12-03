using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>hs_hr_custom_fields</c> (Pim module).</summary>
public class CustomField
{
    public int FieldNum { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Type { get; set; }
    public string? Screen { get; set; }
    public string? ExtraData { get; set; }
}
