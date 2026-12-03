using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_buzz_share</c> (Buzz module).</summary>
public class BuzzShare
{
    public long Id { get; set; }
    public int? NumOfLikes { get; set; }
    public int? NumOfComments { get; set; }
    public short Type { get; set; }
    public string? Text { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
    public long PostId { get; set; }
    public int EmployeeNumber { get; set; }
    public BuzzPost Post { get; set; } = null!;
    public Employee Employee { get; set; } = null!;
}
