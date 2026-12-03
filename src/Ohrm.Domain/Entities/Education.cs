using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_education</c> (Admin module).</summary>
public class Education
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
