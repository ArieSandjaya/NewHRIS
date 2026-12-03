using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_job_vacancy_attachment</c> (Recruitment module).</summary>
public class VacancyAttachment
{
    public int Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string? FileType { get; set; }
    public int FileSize { get; set; }
    public byte[]? FileContent { get; set; }
    public int? AttachmentType { get; set; }
    public string? Comment { get; set; }
    public int VacancyId { get; set; }
    public Vacancy Vacancy { get; set; } = null!;
}
