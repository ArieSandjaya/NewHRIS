using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_performance_tracker_log</c> (Performance module).</summary>
public class PerformanceTrackerLog
{
    public int Id { get; set; }
    public string? Log { get; set; }
    public string? Comment { get; set; }
    public int? Status { get; set; }
    public string? Achievement { get; set; }
    public DateTime? AddedDate { get; set; }
    public DateTime? ModifiedDate { get; set; }
    public int? PerformanceTrackId { get; set; }
    public int? ReviewerId { get; set; }
    public int? UserId { get; set; }
    public PerformanceTracker? PerformanceTracker { get; set; }
    public Employee? Employee { get; set; }
    public User? User { get; set; }
}
