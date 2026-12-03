using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_job_candidate</c> (Recruitment module).</summary>
public class Candidate
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? ContactNumber { get; set; }
    public int Status { get; set; }
    public string? Comment { get; set; }
    public int ModeOfApplication { get; set; }
    public DateTime DateOfApplication { get; set; }
    public int? CvFileId { get; set; }
    public string? CvTextVersion { get; set; }
    public string? Keywords { get; set; }
    public bool ConsentToKeepData { get; set; }
    public int? AddedPerson { get; set; }
    public Employee? AddedPersonNav { get; set; }
}
