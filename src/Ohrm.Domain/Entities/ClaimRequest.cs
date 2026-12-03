using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_claim_request</c> (Claim module).</summary>
public class ClaimRequest
{
    public int Id { get; set; }
    public string ReferenceId { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsDeleted { get; set; }
    public string? Status { get; set; }
    public DateTime? CreatedDate { get; set; }
    public DateTime? SubmittedDate { get; set; }
    public int? EmpNumber { get; set; }
    public int? AddedBy { get; set; }
    public int? EventTypeId { get; set; }
    public string CurrencyId { get; set; }
    public Employee? Employee { get; set; }
    public User? User { get; set; }
    public ClaimEvent? ClaimEvent { get; set; }
    public CurrencyType CurrencyType { get; set; } = null!;
}
