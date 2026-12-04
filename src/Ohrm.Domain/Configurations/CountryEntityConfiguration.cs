using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class CountryEntityConfiguration : IEntityTypeConfiguration<Country>
{
    public void Configure(EntityTypeBuilder<Country> b)
    {
        b.ToTable("hs_hr_country");
        b.HasKey(x => x.CountryCode);
        b.Property(x => x.CountryCode).HasColumnName("cou_code").HasMaxLength(2).ValueGeneratedNever();
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(80);
        b.Property(x => x.CountryName).HasColumnName("cou_name").HasMaxLength(80);
        b.Property(x => x.Iso3).HasColumnName("iso3").HasMaxLength(3);
        b.Property(x => x.NumCode).HasColumnName("numcode");
    }
}
