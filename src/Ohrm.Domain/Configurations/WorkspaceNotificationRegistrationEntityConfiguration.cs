using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class WorkspaceNotificationRegistrationEntityConfiguration : IEntityTypeConfiguration<WorkspaceNotificationRegistration>
{
    public void Configure(EntityTypeBuilder<WorkspaceNotificationRegistration> b)
    {
        b.ToTable("ohrm_workspace_notification_registration");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Provider).HasColumnName("provider").HasMaxLength(20);
        b.Property(x => x.EventType).HasColumnName("event_type").HasMaxLength(32);
        b.Property(x => x.WebhookUrl).HasColumnName("webhook_url").HasColumnType("longtext");
        b.Property(x => x.ChannelLabel).HasColumnName("channel_label").HasMaxLength(100);
        b.Property(x => x.Timezone).HasColumnName("timezone").HasMaxLength(64);
        b.Property(x => x.DailySendTime).HasColumnName("daily_send_time").HasMaxLength(5);
        b.Property(x => x.Active).HasColumnName("is_active");
        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at");
    }
}
