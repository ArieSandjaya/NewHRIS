using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_oauth2_client</c> (CoreOAuth module).</summary>
public class OAuthClient
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string? ClientSecret { get; set; }
    public string RedirectUri { get; set; } = string.Empty;
    public bool Confidential { get; set; }
    public bool Enabled { get; set; }
}
