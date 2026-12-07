using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class OperationalCountryEntityConfiguration : IEntityTypeConfiguration<OperationalCountry>
{
    public void Configure(EntityTypeBuilder<OperationalCountry> b)
    {
        b.ToTable("ohrm_operational_country");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.CountryCode).HasColumnName("country_code");
        b.HasOne(x => x.Country).WithMany().HasForeignKey(x => x.CountryCode).OnDelete(DeleteBehavior.NoAction);
    }
}
