using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_filter_field</c> (Core module).</summary>
public class FilterField
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string WhereClausePart { get; set; } = string.Empty;
    public string? FilterFieldWidget { get; set; }
    public int ConditionNo { get; set; }
    public string? Required { get; set; }
    public string? ClassName { get; set; }
    public long ReportGroupId { get; set; }
    public ReportGroup ReportGroup { get; set; } = null!;
}
