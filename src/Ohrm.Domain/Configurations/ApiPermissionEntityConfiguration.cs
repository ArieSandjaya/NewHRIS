using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class ApiPermissionEntityConfiguration : IEntityTypeConfiguration<ApiPermission>
{
    public void Configure(EntityTypeBuilder<ApiPermission> b)
    {
        b.ToTable("ohrm_api_permission");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.ApiName).HasColumnName("api_name").HasMaxLength(255);
        b.Property(x => x.ModuleId).HasColumnName("module_id");
        b.Property(x => x.DataGroupId).HasColumnName("data_group_id");
        b.HasOne(x => x.Module).WithMany().HasForeignKey(x => x.ModuleId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.DataGroup).WithMany().HasForeignKey(x => x.DataGroupId).OnDelete(DeleteBehavior.NoAction);
    }
}
