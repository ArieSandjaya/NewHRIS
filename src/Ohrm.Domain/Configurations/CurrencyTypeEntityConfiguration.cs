using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class CurrencyTypeEntityConfiguration : IEntityTypeConfiguration<CurrencyType>
{
    public void Configure(EntityTypeBuilder<CurrencyType> b)
    {
        b.ToTable("hs_hr_currency_type");
        b.HasKey(x => x.Id);
        b.Property(x => x.Code).HasColumnName("code");
        b.Property(x => x.Id).HasColumnName("currency_id").HasMaxLength(3).ValueGeneratedNever();
        b.Property(x => x.Name).HasColumnName("currency_name").HasMaxLength(70);
    }
}
