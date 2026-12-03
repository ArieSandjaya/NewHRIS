using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_workspace_notification_registration</c> (WorkspaceNotifications module).</summary>
public class WorkspaceNotificationRegistration
{
    public int Id { get; set; }
    public string Provider { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public string WebhookUrl { get; set; } = string.Empty;
    public string? ChannelLabel { get; set; }
    public string Timezone { get; set; } = string.Empty;
    public string DailySendTime { get; set; } = string.Empty;
    public bool Active { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
