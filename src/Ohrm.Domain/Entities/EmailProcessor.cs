using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_email_processor</c> (Core module).</summary>
public class EmailProcessor
{
    public int Id { get; set; }
    public string? ClassName { get; set; }
    public int EmailId { get; set; }
    public Email Email { get; set; } = null!;
}
