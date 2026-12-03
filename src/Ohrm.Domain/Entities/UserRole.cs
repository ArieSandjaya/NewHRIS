using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_user_role</c> (Core module).</summary>
public class UserRole
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public bool? IsAssignable { get; set; }
    public bool? IsPredefined { get; set; }
}
