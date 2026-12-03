using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_email_template</c> (Core module).</summary>
public class EmailTemplate
{
    public int Id { get; set; }
    public string? Locale { get; set; }
    public string? PerformerRole { get; set; }
    public string? RecipientRole { get; set; }
    public string? Subject { get; set; }
    public string? Body { get; set; }
    public int EmailId { get; set; }
    public Email Email { get; set; } = null!;
}
