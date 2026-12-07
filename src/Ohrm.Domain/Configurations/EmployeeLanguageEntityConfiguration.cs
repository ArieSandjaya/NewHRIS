using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class EmployeeLanguageEntityConfiguration : IEntityTypeConfiguration<EmployeeLanguage>
{
    public void Configure(EntityTypeBuilder<EmployeeLanguage> b)
    {
        b.ToTable("hs_hr_emp_language");
        b.HasKey(x => new { x.EmpNumber, x.LangId, x.Fluency });
        b.Property(x => x.Fluency).HasColumnName("fluency").ValueGeneratedNever();
        b.Property(x => x.Competency).HasColumnName("competency");
        b.Property(x => x.Comment).HasColumnName("comments").HasMaxLength(100);
        b.Property(x => x.EmpNumber).HasColumnName("emp_number");
        b.Property(x => x.LangId).HasColumnName("lang_id");
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmpNumber).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Language).WithMany().HasForeignKey(x => x.LangId).OnDelete(DeleteBehavior.NoAction);
    }
}
