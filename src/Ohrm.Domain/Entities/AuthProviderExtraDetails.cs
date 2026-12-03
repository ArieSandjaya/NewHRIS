using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_auth_provider_extra_details</c> (OpenidAuthentication module).</summary>
public class AuthProviderExtraDetails
{
    public int Id { get; set; }
    public string ClientId { get; set; } = string.Empty;
    public string? ClientSecret { get; set; }
    public int ProviderId { get; set; }
    public OpenIdProvider OpenIdProvider { get; set; } = null!;
}
