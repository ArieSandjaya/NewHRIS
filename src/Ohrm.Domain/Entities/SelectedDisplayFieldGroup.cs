using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_selected_display_field_group</c> (Core module).</summary>
public class SelectedDisplayFieldGroup
{
    public uint Id { get; set; }
    public long ReportId { get; set; }
    public uint DisplayFieldGroupId { get; set; }
    public Report Report { get; set; } = null!;
    public DisplayFieldGroup DisplayFieldGroup { get; set; } = null!;
}
