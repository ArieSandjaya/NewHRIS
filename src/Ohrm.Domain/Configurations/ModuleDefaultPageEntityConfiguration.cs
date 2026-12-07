using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class ModuleDefaultPageEntityConfiguration : IEntityTypeConfiguration<ModuleDefaultPage>
{
    public void Configure(EntityTypeBuilder<ModuleDefaultPage> b)
    {
        b.ToTable("ohrm_module_default_page");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Action).HasColumnName("action").HasMaxLength(255);
        b.Property(x => x.EnableClass).HasColumnName("enable_class").HasMaxLength(100);
        b.Property(x => x.Priority).HasColumnName("priority");
        b.Property(x => x.UserRoleId).HasColumnName("user_role_id");
        b.Property(x => x.ModuleId).HasColumnName("module_id");
        b.HasOne(x => x.UserRole).WithMany().HasForeignKey(x => x.UserRoleId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Module).WithMany().HasForeignKey(x => x.ModuleId).OnDelete(DeleteBehavior.NoAction);
    }
}
