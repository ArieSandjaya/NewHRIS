using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_module_default_page</c> (Core module).</summary>
public class ModuleDefaultPage
{
    public int Id { get; set; }
    public string? Action { get; set; }
    public string? EnableClass { get; set; }
    public int Priority { get; set; }
    public int UserRoleId { get; set; }
    public int ModuleId { get; set; }
    public UserRole UserRole { get; set; } = null!;
    public Module Module { get; set; } = null!;
}
