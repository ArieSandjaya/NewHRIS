using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_workspace_notification_registration_subunit</c> (WorkspaceNotifications module).</summary>
public class WorkspaceNotificationRegistrationSubunit
{
    public int RegistrationId { get; set; }
    public int SubunitId { get; set; }
    public WorkspaceNotificationRegistration WorkspaceNotificationRegistration { get; set; } = null!;
    public Subunit SubunitRef { get; set; } = null!;
}
