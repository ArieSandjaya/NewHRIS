using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_group_field</c> (Core module).</summary>
public class GroupField
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string GroupByClause { get; set; } = string.Empty;
    public string? GroupFieldWidget { get; set; }
}
