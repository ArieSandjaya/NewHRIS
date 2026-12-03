using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_home_page</c> (Core module).</summary>
public class HomePage
{
    public int Id { get; set; }
    public string? Action { get; set; }
    public string? EnableClass { get; set; }
    public int Priority { get; set; }
    public int UserRoleId { get; set; }
    public UserRole UserRole { get; set; } = null!;
}
