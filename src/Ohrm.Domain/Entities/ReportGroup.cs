using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_report_group</c> (Core module).</summary>
public class ReportGroup
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string CoreSql { get; set; } = string.Empty;
}
