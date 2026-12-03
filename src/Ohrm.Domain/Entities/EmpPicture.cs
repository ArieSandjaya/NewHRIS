using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>hs_hr_emp_picture</c> (Pim module).</summary>
public class EmpPicture
{
    public byte[]? Picture { get; set; }
    public string? Filename { get; set; }
    public string? FileType { get; set; }
    public string? Size { get; set; }
    public string? Width { get; set; }
    public string? Height { get; set; }
    public int EmpNumber { get; set; }
    public Employee Employee { get; set; } = null!;
}
