using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_openid_provider</c> (OpenidAuthentication module).</summary>
public class OpenIdProvider
{
    public int Id { get; set; }
    public string? ProviderName { get; set; }
    public string? ProviderUrl { get; set; }
    public bool Status { get; set; }
    public bool RequireVerifiedEmail { get; set; }
    public bool RequireMatchingSubject { get; set; }
}
