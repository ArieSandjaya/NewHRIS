using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_kpi</c> (Performance module).</summary>
public class Kpi
{
    public long Id { get; set; }
    public string? Title { get; set; }
    public int? MinRating { get; set; }
    public int? MaxRating { get; set; }
    public bool? DefaultKpi { get; set; }
    public DateTime? DeletedAt { get; set; }
    public int JobTitleCode { get; set; }
    public JobTitle JobTitle { get; set; } = null!;
}
