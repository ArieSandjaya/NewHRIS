using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class DataGroupPermissionEntityConfiguration : IEntityTypeConfiguration<DataGroupPermission>
{
    public void Configure(EntityTypeBuilder<DataGroupPermission> b)
    {
        b.ToTable("ohrm_user_role_data_group");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.CanRead).HasColumnName("can_read");
        b.Property(x => x.CanCreate).HasColumnName("can_create");
        b.Property(x => x.CanUpdate).HasColumnName("can_update");
        b.Property(x => x.CanDelete).HasColumnName("can_delete");
        b.Property(x => x.Self).HasColumnName("self");
        b.Property(x => x.DataGroupId).HasColumnName("data_group_id");
        b.Property(x => x.UserRoleId).HasColumnName("user_role_id");
        b.HasOne(x => x.DataGroup).WithMany().HasForeignKey(x => x.DataGroupId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.UserRole).WithMany().HasForeignKey(x => x.UserRoleId).OnDelete(DeleteBehavior.NoAction);
    }
}
