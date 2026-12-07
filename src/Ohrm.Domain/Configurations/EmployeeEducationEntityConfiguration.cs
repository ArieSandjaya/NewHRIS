using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class EmployeeEducationEntityConfiguration : IEntityTypeConfiguration<EmployeeEducation>
{
    public void Configure(EntityTypeBuilder<EmployeeEducation> b)
    {
        b.ToTable("ohrm_emp_education");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Institute).HasColumnName("institute").HasMaxLength(100);
        b.Property(x => x.Major).HasColumnName("major").HasMaxLength(100);
        b.Property(x => x.Year).HasColumnName("year").HasColumnType("decimal(4,0)");
        b.Property(x => x.Score).HasColumnName("score").HasMaxLength(25);
        b.Property(x => x.StartDate).HasColumnName("start_date").HasColumnType("date");
        b.Property(x => x.EndDate).HasColumnName("end_date").HasColumnType("date");
        b.Property(x => x.EmpNumber).HasColumnName("emp_number");
        b.Property(x => x.EducationId).HasColumnName("education_id");
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmpNumber).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Education).WithMany().HasForeignKey(x => x.EducationId).OnDelete(DeleteBehavior.NoAction);
    }
}
