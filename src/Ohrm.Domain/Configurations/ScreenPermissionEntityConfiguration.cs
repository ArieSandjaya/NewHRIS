using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class ScreenPermissionEntityConfiguration : IEntityTypeConfiguration<ScreenPermission>
{
    public void Configure(EntityTypeBuilder<ScreenPermission> b)
    {
        b.ToTable("ohrm_user_role_screen");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.CanRead).HasColumnName("can_read");
        b.Property(x => x.CanCreate).HasColumnName("can_create");
        b.Property(x => x.CanUpdate).HasColumnName("can_update");
        b.Property(x => x.CanDelete).HasColumnName("can_delete");
        b.Property(x => x.UserRoleId).HasColumnName("user_role_id");
        b.Property(x => x.ScreenId).HasColumnName("screen_id");
        b.HasOne(x => x.UserRole).WithMany().HasForeignKey(x => x.UserRoleId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Screen).WithMany().HasForeignKey(x => x.ScreenId).OnDelete(DeleteBehavior.NoAction);
    }
}
