using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_workspace_notification_log</c> (WorkspaceNotifications module).</summary>
public class WorkspaceNotificationLog
{
    public int Id { get; set; }
    public string EventType { get; set; } = string.Empty;
    public DateTime EventDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public int RecipientCount { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime? CreatedAt { get; set; }
    public int? RegistrationId { get; set; }
    public WorkspaceNotificationRegistration? Registration { get; set; }
}
