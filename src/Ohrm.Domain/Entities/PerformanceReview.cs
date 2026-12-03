using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_performance_review</c> (Performance module).</summary>
public class PerformanceReview
{
    public int Id { get; set; }
    public int? StatusId { get; set; }
    public DateTime? ReviewPeriodStart { get; set; }
    public DateTime? ReviewPeriodEnd { get; set; }
    public DateTime? DueDate { get; set; }
    public DateTime? CompletedDate { get; set; }
    public DateTime? ActivatedDate { get; set; }
    public string? FinalComment { get; set; }
    public decimal? FinalRate { get; set; }
    public int? JobTitleCode { get; set; }
    public int? DepartmentId { get; set; }
    public int? EmployeeNumber { get; set; }
    public JobTitle? JobTitle { get; set; }
    public Subunit? Subunit { get; set; }
    public Employee? Employee { get; set; }
}
