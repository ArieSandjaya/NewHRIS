using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_job_interview_attachment</c> (Recruitment module).</summary>
public class InterviewAttachment
{
    public int Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string? FileType { get; set; }
    public int FileSize { get; set; }
    public byte[]? FileContent { get; set; }
    public int? AttachmentType { get; set; }
    public string? Comment { get; set; }
    public int InterviewId { get; set; }
    public Interview Interview { get; set; } = null!;
}
