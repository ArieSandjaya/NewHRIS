using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>hs_hr_config</c> (Core module).</summary>
public class Config
{
    public string Name { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}
