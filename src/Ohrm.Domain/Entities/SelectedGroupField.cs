using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_selected_group_field</c> (Core module).</summary>
public class SelectedGroupField
{
    public long GroupFieldId { get; set; }
    public long SummaryDisplayFieldId { get; set; }
    public long ReportId { get; set; }
    public GroupField GroupField { get; set; } = null!;
    public SummaryDisplayField SummaryDisplayField { get; set; } = null!;
    public Report Report { get; set; } = null!;
}
