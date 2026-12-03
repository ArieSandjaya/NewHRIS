using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_selected_filter_field</c> (Core module).</summary>
public class SelectedFilterField
{
    public long FilterFieldOrder { get; set; }
    public string? X { get; set; }
    public string? Y { get; set; }
    public string? Operator { get; set; }
    public string Type { get; set; } = string.Empty;
    public long ReportId { get; set; }
    public long FilterFieldId { get; set; }
    public Report Report { get; set; } = null!;
    public FilterField FilterField { get; set; } = null!;
}
