using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_email_configuration</c> (Admin module).</summary>
public class EmailConfiguration
{
    public int Id { get; set; }
    public string? MailType { get; set; }
    public string SentAs { get; set; } = string.Empty;
    public string? SmtpHost { get; set; }
    public int? SmtpPort { get; set; }
    public string? SmtpUsername { get; set; }
    public string? SmtpPassword { get; set; }
    public string? SmtpAuthType { get; set; }
    public string? SmtpSecurityType { get; set; }
}
