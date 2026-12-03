using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_user_role_screen</c> (Core module).</summary>
public class ScreenPermission
{
    public int Id { get; set; }
    public bool CanRead { get; set; }
    public bool CanCreate { get; set; }
    public bool CanUpdate { get; set; }
    public bool CanDelete { get; set; }
    public int UserRoleId { get; set; }
    public int ScreenId { get; set; }
    public UserRole UserRole { get; set; } = null!;
    public Screen Screen { get; set; } = null!;
}
