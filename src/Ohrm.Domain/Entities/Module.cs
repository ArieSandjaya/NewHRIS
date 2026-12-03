using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_module</c> (Core module).</summary>
public class Module
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public bool? Status { get; set; }
}
