using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_reviewer_group</c> (Performance module).</summary>
public class ReviewerGroup
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public int? Piority { get; set; }
}
