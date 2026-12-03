using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_selected_display_field</c> (Core module).</summary>
public class SelectedDisplayField
{
    public long Id { get; set; }
    public long DisplayFieldId { get; set; }
    public long ReportId { get; set; }
    public DisplayField DisplayField { get; set; } = null!;
    public Report Report { get; set; } = null!;
}
