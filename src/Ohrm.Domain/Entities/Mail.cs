using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_mail_queue</c> (Core module).</summary>
public class Mail
{
    public int Id { get; set; }
    /// <remarks>PHP serialize() payload in the legacy app.</remarks>
    public string ToList { get; set; } = string.Empty;
    /// <remarks>PHP serialize() payload in the legacy app.</remarks>
    public string? CcList { get; set; }
    /// <remarks>PHP serialize() payload in the legacy app.</remarks>
    public string? BccList { get; set; }
    public string? Subject { get; set; }
    public string Body { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? SentAt { get; set; }
    public string? Status { get; set; }
    public string? ContentType { get; set; }
}
