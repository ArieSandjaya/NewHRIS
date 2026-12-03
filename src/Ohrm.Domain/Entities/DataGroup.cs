using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_data_group</c> (Core module).</summary>
public class DataGroup
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool? CanRead { get; set; }
    public bool? CanCreate { get; set; }
    public bool? CanUpdate { get; set; }
    public bool? CanDelete { get; set; }
}
