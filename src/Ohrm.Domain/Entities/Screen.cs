using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_screen</c> (Core module).</summary>
public class Screen
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ActionUrl { get; set; } = string.Empty;
    public string? MenuConfigurator { get; set; }
    public int ModuleId { get; set; }
    public Module Module { get; set; } = null!;
}
