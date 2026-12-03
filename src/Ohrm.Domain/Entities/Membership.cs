using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_membership</c> (Admin module).</summary>
public class Membership
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
