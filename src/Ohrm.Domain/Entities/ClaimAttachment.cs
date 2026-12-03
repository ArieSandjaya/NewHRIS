using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_claim_attachment</c> (Claim module).</summary>
public class ClaimAttachment
{
    public int RequestId { get; set; }
    public long AttachId { get; set; }
    public int? Size { get; set; }
    public string? Description { get; set; }
    public string? Filename { get; set; }
    public byte[]? Attachment { get; set; }
    public string? FileType { get; set; }
    public DateTime? AttachedDate { get; set; }
    public int? AttachedBy { get; set; }
    public User? User { get; set; }
}
