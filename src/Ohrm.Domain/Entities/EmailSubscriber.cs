using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_email_subscriber</c> (Admin module).</summary>
public class EmailSubscriber
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int NotificationId { get; set; }
    public EmailNotification EmailNotification { get; set; } = null!;
}
