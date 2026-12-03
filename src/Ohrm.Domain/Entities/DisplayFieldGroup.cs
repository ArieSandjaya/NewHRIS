using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_display_field_group</c> (Core module).</summary>
public class DisplayFieldGroup
{
    public uint Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsList { get; set; }
    public long ReportGroupId { get; set; }
    public ReportGroup ReportGroup { get; set; } = null!;
}
