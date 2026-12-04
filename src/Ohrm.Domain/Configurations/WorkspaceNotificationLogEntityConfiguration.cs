using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class WorkspaceNotificationLogEntityConfiguration : IEntityTypeConfiguration<WorkspaceNotificationLog>
{
    public void Configure(EntityTypeBuilder<WorkspaceNotificationLog> b)
    {
        b.ToTable("ohrm_workspace_notification_log");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.EventType).HasColumnName("event_type").HasMaxLength(32);
        b.Property(x => x.EventDate).HasColumnName("event_date").HasColumnType("date");
        b.Property(x => x.Status).HasColumnName("status").HasMaxLength(20);
        b.Property(x => x.RecipientCount).HasColumnName("recipient_count");
        b.Property(x => x.ErrorMessage).HasColumnName("error_message").HasColumnType("longtext");
        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.Property(x => x.RegistrationId).HasColumnName("registration_id");
        b.HasOne(x => x.Registration).WithMany().HasForeignKey(x => x.RegistrationId).OnDelete(DeleteBehavior.Cascade);
    }
}
