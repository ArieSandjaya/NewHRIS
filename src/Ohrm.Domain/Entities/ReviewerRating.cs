using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_reviewer_rating</c> (Performance module).</summary>
public class ReviewerRating
{
    public int Id { get; set; }
    public decimal? Rating { get; set; }
    public string? Comment { get; set; }
    public int? ReviewId { get; set; }
    public int ReviewerId { get; set; }
    public long? KpiId { get; set; }
    public PerformanceReview? PerformanceReview { get; set; }
    public Reviewer Reviewer { get; set; } = null!;
    public Kpi? Kpi { get; set; }
}
