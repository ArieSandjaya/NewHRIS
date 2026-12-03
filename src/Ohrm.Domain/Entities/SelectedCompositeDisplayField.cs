using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_selected_composite_display_field</c> (Core module).</summary>
public class SelectedCompositeDisplayField
{
    public long Id { get; set; }
    public long CompositeDisplayFieldId { get; set; }
    public long ReportId { get; set; }
    public CompositeDisplayField CompositeDisplayField { get; set; } = null!;
    public Report Report { get; set; } = null!;
}
