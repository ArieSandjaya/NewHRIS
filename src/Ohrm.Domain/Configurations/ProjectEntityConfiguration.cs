using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class ProjectEntityConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> b)
    {
        b.ToTable("ohrm_project");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("project_id").ValueGeneratedOnAdd();
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(100);
        b.Property(x => x.Description).HasColumnName("description").HasMaxLength(256);
        b.Property(x => x.Deleted).HasColumnName("is_deleted");
        b.Property(x => x.CustomerId).HasColumnName("customer_id");
        b.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.NoAction);
    }
}
