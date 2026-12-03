using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_license</c> (Admin module).</summary>
public class License
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
