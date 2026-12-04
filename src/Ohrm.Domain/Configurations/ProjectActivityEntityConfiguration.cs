using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class ProjectActivityEntityConfiguration : IEntityTypeConfiguration<ProjectActivity>
{
    public void Configure(EntityTypeBuilder<ProjectActivity> b)
    {
        b.ToTable("ohrm_project_activity");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("activity_id").ValueGeneratedOnAdd();
        b.Property(x => x.Deleted).HasColumnName("is_deleted");
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(110);
        b.Property(x => x.ProjectId).HasColumnName("project_id");
        b.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.NoAction);
    }
}
