using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_email_notification</c> (Admin module).</summary>
public class EmailNotification
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Enabled { get; set; }
}
