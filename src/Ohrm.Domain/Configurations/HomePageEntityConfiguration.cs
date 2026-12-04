using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class HomePageEntityConfiguration : IEntityTypeConfiguration<HomePage>
{
    public void Configure(EntityTypeBuilder<HomePage> b)
    {
        b.ToTable("ohrm_home_page");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Action).HasColumnName("action").HasMaxLength(255);
        b.Property(x => x.EnableClass).HasColumnName("enable_class").HasMaxLength(100);
        b.Property(x => x.Priority).HasColumnName("priority");
        b.Property(x => x.UserRoleId).HasColumnName("user_role_id");
        b.HasOne(x => x.UserRole).WithMany().HasForeignKey(x => x.UserRoleId).OnDelete(DeleteBehavior.NoAction);
    }
}
