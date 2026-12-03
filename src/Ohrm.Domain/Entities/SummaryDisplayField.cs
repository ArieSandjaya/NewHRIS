using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_summary_display_field</c> (Core module).</summary>
public class SummaryDisplayField
{
    public long Id { get; set; }
    public string Function { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string? FieldAlias { get; set; }
    public string Sortable { get; set; } = string.Empty;
    public string? SortOrder { get; set; }
    public string? SortField { get; set; }
    public string ElementType { get; set; } = string.Empty;
    public string ElementProperty { get; set; } = string.Empty;
    public string Width { get; set; } = string.Empty;
    public string? Exportable { get; set; }
    public string? TextAlignmentStyle { get; set; }
    public bool IsValueList { get; set; }
    public string? DefaultValue { get; set; }
    public uint? DisplayFieldGroupId { get; set; }
    public DisplayFieldGroup? DisplayFieldGroup { get; set; }
}
