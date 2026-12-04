using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class ProvinceEntityConfiguration : IEntityTypeConfiguration<Province>
{
    public void Configure(EntityTypeBuilder<Province> b)
    {
        b.ToTable("hs_hr_province");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.ProvinceName).HasColumnName("province_name").HasMaxLength(40);
        b.Property(x => x.ProvinceCode).HasColumnName("province_code").HasMaxLength(2);
        b.Property(x => x.CountryCode).HasColumnName("cou_code").HasMaxLength(2);
    }
}
