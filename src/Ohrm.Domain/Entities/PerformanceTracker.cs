using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_performance_track</c> (Performance module).</summary>
public class PerformanceTracker
{
    public int Id { get; set; }
    public string TrackerName { get; set; } = string.Empty;
    public DateTime? AddedDate { get; set; }
    public DateTime? ModifiedDate { get; set; }
    public int? Status { get; set; }
    public int EmpNumber { get; set; }
    public int? AddedBy { get; set; }
    public Employee Employee { get; set; } = null!;
    public Employee? AddedByNav { get; set; }
}
