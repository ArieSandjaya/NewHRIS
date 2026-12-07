using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class EmpUsTaxExemptionEntityConfiguration : IEntityTypeConfiguration<EmpUsTaxExemption>
{
    public void Configure(EntityTypeBuilder<EmpUsTaxExemption> b)
    {
        b.ToTable("hs_hr_emp_us_tax");
        b.HasKey(x => x.EmpNumber);
        b.Property(x => x.FederalStatus).HasColumnName("tax_federal_status").HasMaxLength(13);
        b.Property(x => x.FederalExemptions).HasColumnName("tax_federal_exceptions");
        b.Property(x => x.State).HasColumnName("tax_state").HasMaxLength(13);
        b.Property(x => x.StateStatus).HasColumnName("tax_state_status").HasMaxLength(13);
        b.Property(x => x.StateExemptions).HasColumnName("tax_state_exceptions");
        b.Property(x => x.UnemploymentState).HasColumnName("tax_unemp_state").HasMaxLength(13);
        b.Property(x => x.WorkState).HasColumnName("tax_work_state").HasMaxLength(13);
        b.Property(x => x.EmpNumber).HasColumnName("emp_number");
        b.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmpNumber).OnDelete(DeleteBehavior.NoAction);
    }
}
