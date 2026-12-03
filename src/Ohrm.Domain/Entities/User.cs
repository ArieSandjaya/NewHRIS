using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_user</c> (Core module).</summary>
public class User
{
    public int Id { get; set; }
    public string? UserName { get; set; }
    public string? UserPassword { get; set; }
    public bool Deleted { get; set; }
    public bool Status { get; set; }
    public DateTime? DateEntered { get; set; }
    public DateTime? DateModified { get; set; }
    public int? ModifiedUserId { get; set; }
    public int? CreatedBy { get; set; }
    public int? EmpNumber { get; set; }
    public int UserRoleId { get; set; }
    public Employee? Employee { get; set; }
    public UserRole UserRole { get; set; } = null!;
}
