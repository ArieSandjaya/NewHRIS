using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_project_admin</c> (Time module).</summary>
public class ProjectAdmin
{
    public int ProjectId { get; set; }
    public int EmpNumber { get; set; }
    public Project Project { get; set; } = null!;
    public Employee Employee { get; set; } = null!;
}
