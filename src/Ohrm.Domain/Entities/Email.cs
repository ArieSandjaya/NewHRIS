using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_email</c> (Core module).</summary>
public class Email
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
