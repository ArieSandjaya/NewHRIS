using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_customer</c> (Time module).</summary>
public class Customer
{
    public int Id { get; set; }
    public bool? Deleted { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}
