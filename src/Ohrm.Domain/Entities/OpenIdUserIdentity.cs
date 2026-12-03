using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_openid_user_identity</c> (OpenidAuthentication module).</summary>
public class OpenIdUserIdentity
{
    public string? UserIdentity { get; set; }
    public int UserId { get; set; }
    public int ProviderId { get; set; }
    public User User { get; set; } = null!;
    public OpenIdProvider OpenIdProvider { get; set; } = null!;
}
