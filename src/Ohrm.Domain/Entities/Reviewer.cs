using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_reviewer</c> (Performance module).</summary>
public class Reviewer
{
    public int Id { get; set; }
    public int? Status { get; set; }
    public DateTime? CompletedDate { get; set; }
    public string? Comment { get; set; }
    public int? ReviewerGroupId { get; set; }
    public int? ReviewId { get; set; }
    public int? EmployeeNumber { get; set; }
    public ReviewerGroup? Group { get; set; }
    public PerformanceReview? Review { get; set; }
    public Employee? Employee { get; set; }
}
