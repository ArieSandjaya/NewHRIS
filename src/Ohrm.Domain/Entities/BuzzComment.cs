using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_buzz_comment</c> (Buzz module).</summary>
public class BuzzComment
{
    public long Id { get; set; }
    public int? NumOfLikes { get; set; }
    public string? Text { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
    public long ShareId { get; set; }
    public int EmployeeNumber { get; set; }
    public BuzzShare Share { get; set; } = null!;
    public Employee Employee { get; set; } = null!;
}
