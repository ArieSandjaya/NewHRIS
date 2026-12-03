using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_buzz_post</c> (Buzz module).</summary>
public class BuzzPost
{
    public long Id { get; set; }
    public string? Text { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
    public int EmployeeNumber { get; set; }
    public Employee Employee { get; set; } = null!;
}
