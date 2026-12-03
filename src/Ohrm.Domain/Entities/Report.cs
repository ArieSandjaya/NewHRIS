using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_report</c> (Core module).</summary>
public class Report
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool UseFilterField { get; set; }
    public string? Type { get; set; }
    public long ReportGroupId { get; set; }
    public ReportGroup ReportGroup { get; set; } = null!;
}
