using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_oauth2_authorization_code</c> (CoreOAuth module).</summary>
public class OAuthAuthorizationCode
{
    public long Id { get; set; }
    public string AuthCode { get; set; } = string.Empty;
    public long ClientId { get; set; }
    public int UserId { get; set; }
    public string RedirectUri { get; set; } = string.Empty;
    public DateTime ExpiryDateTime { get; set; }
    public bool Revoked { get; set; }
}
