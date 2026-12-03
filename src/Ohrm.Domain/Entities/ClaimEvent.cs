using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_claim_event</c> (Claim module).</summary>
public class ClaimEvent
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool? Status { get; set; }
    public bool IsDeleted { get; set; }
    public int? AddedBy { get; set; }
    public User? User { get; set; }
}
