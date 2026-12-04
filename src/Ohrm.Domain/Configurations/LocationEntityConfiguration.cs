using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class LocationEntityConfiguration : IEntityTypeConfiguration<Location>
{
    public void Configure(EntityTypeBuilder<Location> b)
    {
        b.ToTable("ohrm_location");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(110);
        b.Property(x => x.Province).HasColumnName("province").HasMaxLength(60);
        b.Property(x => x.City).HasColumnName("city").HasMaxLength(60);
        b.Property(x => x.Address).HasColumnName("address").HasMaxLength(255);
        b.Property(x => x.ZipCode).HasColumnName("zip_code").HasMaxLength(35);
        b.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(35);
        b.Property(x => x.Fax).HasColumnName("fax").HasMaxLength(35);
        b.Property(x => x.Note).HasColumnName("notes").HasMaxLength(255);
        b.Property(x => x.CountryCode).HasColumnName("country_code");
        b.HasOne(x => x.Country).WithMany().HasForeignKey(x => x.CountryCode).OnDelete(DeleteBehavior.NoAction);
    }
}
