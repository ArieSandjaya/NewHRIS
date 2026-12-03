using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_job_candidate_history</c> (Recruitment module).</summary>
public class CandidateHistory
{
    public int Id { get; set; }
    public string? CandidateVacancyName { get; set; }
    public int Action { get; set; }
    public DateTime PerformedDate { get; set; }
    public string? Note { get; set; }
    public string? Interviewers { get; set; }
    public int CandidateId { get; set; }
    public int? VacancyId { get; set; }
    public int? InterviewId { get; set; }
    public int? PerformedBy { get; set; }
    public Candidate Candidate { get; set; } = null!;
    public Vacancy? Vacancy { get; set; }
    public Interview? Interview { get; set; }
    public Employee? PerformedByNav { get; set; }
}
