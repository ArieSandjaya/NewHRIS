using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_job_specification_attachment</c> (Admin module).</summary>
public class JobSpecificationAttachment
{
    public int Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string? FileType { get; set; }
    public int FileSize { get; set; }
    public byte[]? FileContent { get; set; }
    public int JobTitleId { get; set; }
    public JobTitle JobTitle { get; set; } = null!;
}
