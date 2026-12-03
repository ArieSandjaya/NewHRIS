using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>hs_hr_emp_attachment</c> (Pim module).</summary>
public class EmployeeAttachment
{
    public int AttachId { get; set; }
    public string? Description { get; set; }
    public string? Filename { get; set; }
    public int? Size { get; set; }
    public byte[]? Attachment { get; set; }
    public string? FileType { get; set; }
    public string? Screen { get; set; }
    public int? AttachedBy { get; set; }
    public string? AttachedByName { get; set; }
    public DateTime? AttachedTime { get; set; }
    public int EmpNumber { get; set; }
    public Employee Employee { get; set; } = null!;
}
