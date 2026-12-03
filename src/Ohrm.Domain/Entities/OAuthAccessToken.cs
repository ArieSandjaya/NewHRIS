using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_oauth2_access_token</c> (CoreOAuth module).</summary>
public class OAuthAccessToken
{
    public long Id { get; set; }
    public string AccessToken { get; set; } = string.Empty;
    public long ClientId { get; set; }
    public int UserId { get; set; }
    public DateTime ExpiryDateTime { get; set; }
    public bool Revoked { get; set; }
}
