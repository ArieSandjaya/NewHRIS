using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_nationality</c> (Admin module).</summary>
public class Nationality
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
