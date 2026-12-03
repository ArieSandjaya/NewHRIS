using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_project_activity</c> (Time module).</summary>
public class ProjectActivity
{
    public int Id { get; set; }
    public bool? Deleted { get; set; }
    public string? Name { get; set; }
    public int ProjectId { get; set; }
    public Project Project { get; set; } = null!;
}
