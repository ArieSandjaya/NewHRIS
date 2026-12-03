using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_performance_tracker_reviewer</c> (Performance module).</summary>
public class PerformanceTrackerReviewer
{
    public int Id { get; set; }
    public DateTime? AddedDate { get; set; }
    public int? Status { get; set; }
    public int PerformanceTrackId { get; set; }
    public int ReviewerId { get; set; }
    public PerformanceTracker PerformanceTracker { get; set; } = null!;
    public Employee Reviewer { get; set; } = null!;
}
