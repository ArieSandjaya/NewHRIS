using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_subunit</c> (Admin module).</summary>
public class Subunit
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? UnitId { get; set; }
    public string? Description { get; set; }
    public ushort? Lft { get; set; }
    public ushort? Rgt { get; set; }
    public ushort? Level { get; set; }
}
