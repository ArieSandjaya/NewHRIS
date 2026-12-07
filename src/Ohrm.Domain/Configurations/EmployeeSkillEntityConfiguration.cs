using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class EmployeeSkillEntityConfiguration : IEntityTypeConfiguration<EmployeeSkill>
{
    public void Configure(EntityTypeBuilder<EmployeeSkill> b)
    {
        b.ToTable("hs_hr_emp_skill");
        b.HasKey(x => new { x.EmpNumber, x.SkillId });
        b.Property(x => x.YearsOfExp).HasColumnName("years_of_exp").HasColumnType("decimal(2,0)");
        b.Property(x => x.Comments).HasColumnName("comments").HasMaxLength(100);
        b.Property(x => x.EmpNumber).HasColumnName("emp_number");
        b.Property(x => x.SkillId).HasColumnName("skill_id");
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmpNumber).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Skill).WithMany().HasForeignKey(x => x.SkillId).OnDelete(DeleteBehavior.NoAction);
    }
}
