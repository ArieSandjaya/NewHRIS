using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class ReportingMethodEntityConfiguration : IEntityTypeConfiguration<ReportingMethod>
{
    public void Configure(EntityTypeBuilder<ReportingMethod> b)
    {
        b.ToTable("ohrm_emp_reporting_method");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("reporting_method_id").ValueGeneratedOnAdd();
        b.Property(x => x.Name).HasColumnName("reporting_method_name").HasMaxLength(100);
    }
}
