using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_project</c> (Time module).</summary>
public class Project
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public bool? Deleted { get; set; }
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
}
