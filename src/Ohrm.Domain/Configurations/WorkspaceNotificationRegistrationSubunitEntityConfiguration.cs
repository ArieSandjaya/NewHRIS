using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class WorkspaceNotificationRegistrationSubunitEntityConfiguration : IEntityTypeConfiguration<WorkspaceNotificationRegistrationSubunit>
{
    public void Configure(EntityTypeBuilder<WorkspaceNotificationRegistrationSubunit> b)
    {
        b.ToTable("ohrm_workspace_notification_registration_subunit");
        b.HasKey(x => new { x.RegistrationId, x.SubunitId });
        b.Property(x => x.RegistrationId).HasColumnName("registration_id");
        b.Property(x => x.SubunitId).HasColumnName("subunit_id");
        b.HasOne(x => x.WorkspaceNotificationRegistration).WithMany().HasForeignKey(x => x.RegistrationId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.SubunitRef).WithMany().HasForeignKey(x => x.SubunitId).OnDelete(DeleteBehavior.Cascade);
    }
}
