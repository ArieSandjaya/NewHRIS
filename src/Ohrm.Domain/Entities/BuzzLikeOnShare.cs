using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_buzz_like_on_share</c> (Buzz module).</summary>
public class BuzzLikeOnShare
{
    public long Id { get; set; }
    public DateTime LikedAtUtc { get; set; }
    public long ShareId { get; set; }
    public int EmployeeNumber { get; set; }
    public BuzzShare Share { get; set; } = null!;
    public Employee Employee { get; set; } = null!;
}
