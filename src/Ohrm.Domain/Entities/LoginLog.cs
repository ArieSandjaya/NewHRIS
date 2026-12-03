using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_login</c> (Authentication module).</summary>
public class LoginLog
{
    public int Id { get; set; }
    public long UserId { get; set; }
    public string? UserName { get; set; }
    public string UserRoleName { get; set; } = string.Empty;
    public int UserRolePredefined { get; set; }
    public DateTime? LoginTime { get; set; }
}
