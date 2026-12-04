using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class PayPeriodEntityConfiguration : IEntityTypeConfiguration<PayPeriod>
{
    public void Configure(EntityTypeBuilder<PayPeriod> b)
    {
        b.ToTable("hs_hr_payperiod");
        b.HasKey(x => x.Code);
        b.Property(x => x.Code).HasColumnName("payperiod_code").HasMaxLength(13).ValueGeneratedNever();
        b.Property(x => x.Name).HasColumnName("payperiod_name").HasMaxLength(100);
    }
}
