using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_buzz_photo</c> (Buzz module).</summary>
public class BuzzPhoto
{
    public long Id { get; set; }
    public byte[]? Photo { get; set; }
    public string? Filename { get; set; }
    public string? FileType { get; set; }
    public string? Size { get; set; }
    public string? Width { get; set; }
    public string? Height { get; set; }
    public long PostId { get; set; }
    public BuzzPost Post { get; set; } = null!;
}
