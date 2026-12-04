using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class LDAPSyncStatusEntityConfiguration : IEntityTypeConfiguration<LDAPSyncStatus>
{
    public void Configure(EntityTypeBuilder<LDAPSyncStatus> b)
    {
        b.ToTable("ohrm_ldap_sync_status");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.SyncStartedAt).HasColumnName("sync_started_at");
        b.Property(x => x.SyncFinishedAt).HasColumnName("sync_finished_at");
        b.Property(x => x.SyncStatus).HasColumnName("sync_status");
        b.Property(x => x.SyncedBy).HasColumnName("synced_by");
        b.HasOne(x => x.SyncedByNav).WithMany().HasForeignKey(x => x.SyncedBy).OnDelete(DeleteBehavior.NoAction);
    }
}
