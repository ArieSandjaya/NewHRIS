using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class ReportToEntityConfiguration : IEntityTypeConfiguration<ReportTo>
{
    public void Configure(EntityTypeBuilder<ReportTo> b)
    {
        b.ToTable("hs_hr_emp_reportto");
        b.HasKey(x => new { x.ErepSupEmpNumber, x.ErepSubEmpNumber, x.ErepReportingMode });
        b.Property(x => x.ErepSupEmpNumber).HasColumnName("erep_sup_emp_number");
        b.Property(x => x.ErepSubEmpNumber).HasColumnName("erep_sub_emp_number");
        b.Property(x => x.ErepReportingMode).HasColumnName("erep_reporting_mode");
        b.HasOne(x => x.Supervisor).WithMany().HasForeignKey(x => x.ErepSupEmpNumber).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Subordinate).WithMany().HasForeignKey(x => x.ErepSubEmpNumber).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.ReportingMethod).WithMany().HasForeignKey(x => x.ErepReportingMode).OnDelete(DeleteBehavior.NoAction);
    }
}
