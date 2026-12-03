using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_reset_password</c> (Authentication module).</summary>
public class ResetPasswordRequest
{
    public ulong Id { get; set; }
    public string ResetEmail { get; set; } = string.Empty;
    public DateTime ResetRequestDate { get; set; }
    public string ResetCode { get; set; } = string.Empty;
    public bool Expired { get; set; }
}
