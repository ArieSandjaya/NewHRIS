using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_user_role_data_group</c> (Core module).</summary>
public class DataGroupPermission
{
    public int Id { get; set; }
    public bool? CanRead { get; set; }
    public bool? CanCreate { get; set; }
    public bool? CanUpdate { get; set; }
    public bool? CanDelete { get; set; }
    public bool? Self { get; set; }
    public int? DataGroupId { get; set; }
    public int? UserRoleId { get; set; }
    public DataGroup? DataGroup { get; set; }
    public UserRole? UserRole { get; set; }
}
