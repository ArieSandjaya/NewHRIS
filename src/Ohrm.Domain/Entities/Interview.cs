using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_job_interview</c> (Recruitment module).</summary>
public class Interview
{
    public int Id { get; set; }
    public string InterviewName { get; set; } = string.Empty;
    public DateTime? InterviewDate { get; set; }
    public TimeSpan? InterviewTime { get; set; }
    public string? Note { get; set; }
    public int? CandidateVacancyId { get; set; }
    public int? CandidateId { get; set; }
    public CandidateVacancy? CandidateVacancy { get; set; }
    public Candidate? Candidate { get; set; }
}
