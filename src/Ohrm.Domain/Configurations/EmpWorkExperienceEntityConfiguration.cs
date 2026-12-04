using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class EmpWorkExperienceEntityConfiguration : IEntityTypeConfiguration<EmpWorkExperience>
{
    public void Configure(EntityTypeBuilder<EmpWorkExperience> b)
    {
        b.ToTable("hs_hr_emp_work_experience");
        b.HasKey(x => new { x.EmpNumber, x.SeqNo });
        b.Property(x => x.SeqNo).HasColumnName("eexp_seqno").HasColumnType("decimal(10,0)").ValueGeneratedNever();
        b.Property(x => x.Employer).HasColumnName("eexp_employer").HasMaxLength(100);
        b.Property(x => x.JobTitle).HasColumnName("eexp_jobtit").HasMaxLength(120);
        b.Property(x => x.FromDate).HasColumnName("eexp_from_date");
        b.Property(x => x.ToDate).HasColumnName("eexp_to_date");
        b.Property(x => x.Comments).HasColumnName("eexp_comments").HasMaxLength(200);
        b.Property(x => x.Internal).HasColumnName("eexp_internal");
        b.Property(x => x.EmpNumber).HasColumnName("emp_number");
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmpNumber).OnDelete(DeleteBehavior.NoAction);
    }
}
