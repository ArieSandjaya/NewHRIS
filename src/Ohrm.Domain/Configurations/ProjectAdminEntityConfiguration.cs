using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class ProjectAdminEntityConfiguration : IEntityTypeConfiguration<ProjectAdmin>
{
    public void Configure(EntityTypeBuilder<ProjectAdmin> b)
    {
        b.ToTable("ohrm_project_admin");
        b.HasKey(x => new { x.ProjectId, x.EmpNumber });
        b.Property(x => x.ProjectId).HasColumnName("project_id");
        b.Property(x => x.EmpNumber).HasColumnName("emp_number");
        b.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmpNumber).OnDelete(DeleteBehavior.NoAction);
    }
}
