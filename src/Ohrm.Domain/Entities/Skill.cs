using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_skill</c> (Admin module).</summary>
public class Skill
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
}
