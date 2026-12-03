using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_enforce_password</c> (Authentication module).</summary>
public class EnforcePasswordRequest
{
    public int Id { get; set; }
    public DateTime? ResetRequestDate { get; set; }
    public string ResetCode { get; set; } = string.Empty;
    public bool Expired { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
}
