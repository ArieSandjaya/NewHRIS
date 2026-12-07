using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class PayGradeCurrencyEntityConfiguration : IEntityTypeConfiguration<PayGradeCurrency>
{
    public void Configure(EntityTypeBuilder<PayGradeCurrency> b)
    {
        b.ToTable("ohrm_pay_grade_currency");
        b.HasKey(x => new { x.PayGradeId, x.CurrencyId });
        b.Property(x => x.MinSalary).HasColumnName("min_salary");
        b.Property(x => x.MaxSalary).HasColumnName("max_salary");
        b.Property(x => x.PayGradeId).HasColumnName("pay_grade_id").ValueGeneratedNever();
        b.Property(x => x.CurrencyId).HasColumnName("currency_id").HasMaxLength(3).ValueGeneratedNever();
        b.HasOne(x => x.PayGrade).WithMany().HasForeignKey(x => x.PayGradeId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.CurrencyType).WithMany().HasForeignKey(x => x.CurrencyId).OnDelete(DeleteBehavior.NoAction);
    }
}
