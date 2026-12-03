using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_job_vacancy</c> (Recruitment module).</summary>
public class Vacancy
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? NumOfPositions { get; set; }
    public bool Status { get; set; }
    public bool IsPublished { get; set; }
    public DateTime DefinedTime { get; set; }
    public DateTime UpdatedTime { get; set; }
    public int JobTitleCode { get; set; }
    public int? HiringManagerId { get; set; }
    public JobTitle JobTitle { get; set; } = null!;
    public Employee? HiringManager { get; set; }
}
