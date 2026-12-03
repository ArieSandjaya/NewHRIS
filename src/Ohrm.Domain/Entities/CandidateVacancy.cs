using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_job_candidate_vacancy</c> (Recruitment module).</summary>
public class CandidateVacancy
{
    public int Id { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime AppliedDate { get; set; }
    public int CandidateId { get; set; }
    public int VacancyId { get; set; }
    public Candidate Candidate { get; set; } = null!;
    public Vacancy Vacancy { get; set; } = null!;
}
