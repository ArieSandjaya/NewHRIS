using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_buzz_like_on_comment</c> (Buzz module).</summary>
public class BuzzLikeOnComment
{
    public long Id { get; set; }
    public DateTime LikedAtUtc { get; set; }
    public long CommentId { get; set; }
    public int EmployeeNumber { get; set; }
    public BuzzComment Comment { get; set; } = null!;
    public Employee Employee { get; set; } = null!;
}
