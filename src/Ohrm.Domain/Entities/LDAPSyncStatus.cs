using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_ldap_sync_status</c> (LDAPAuthentication module).</summary>
public class LDAPSyncStatus
{
    public int Id { get; set; }
    public DateTime SyncStartedAt { get; set; }
    public DateTime? SyncFinishedAt { get; set; }
    public int SyncStatus { get; set; }
    public int? SyncedBy { get; set; }
    public User? SyncedByNav { get; set; }
}
