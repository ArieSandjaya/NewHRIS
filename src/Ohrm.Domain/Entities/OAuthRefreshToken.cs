using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_oauth2_refresh_token</c> (CoreOAuth module).</summary>
public class OAuthRefreshToken
{
    public long Id { get; set; }
    public string RefreshToken { get; set; } = string.Empty;
    public string AccessToken { get; set; } = string.Empty;
    public DateTime ExpiryDateTime { get; set; }
    public bool Revoked { get; set; }
}
