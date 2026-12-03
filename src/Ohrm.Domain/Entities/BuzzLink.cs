using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_buzz_link</c> (Buzz module).</summary>
public class BuzzLink
{
    public long Id { get; set; }
    public string Link { get; set; } = string.Empty;
    public string? OriginalLink { get; set; }
    public long PostId { get; set; }
    public BuzzPost Post { get; set; } = null!;
}
