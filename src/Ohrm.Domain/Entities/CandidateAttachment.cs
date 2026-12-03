using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_job_candidate_attachment</c> (Recruitment module).</summary>
public class CandidateAttachment
{
    public int Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string? FileType { get; set; }
    public int FileSize { get; set; }
    public byte[]? FileContent { get; set; }
    public int? AttachmentType { get; set; }
    public int CandidateId { get; set; }
    public Candidate Candidate { get; set; } = null!;
}
