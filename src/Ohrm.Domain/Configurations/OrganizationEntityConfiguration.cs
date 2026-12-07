using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class OrganizationEntityConfiguration : IEntityTypeConfiguration<Organization>
{
    public void Configure(EntityTypeBuilder<Organization> b)
    {
        b.ToTable("ohrm_organization_gen_info");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(100);
        b.Property(x => x.TaxId).HasColumnName("tax_id").HasMaxLength(30);
        b.Property(x => x.RegistrationNumber).HasColumnName("registration_number").HasMaxLength(30);
        b.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(30);
        b.Property(x => x.Fax).HasColumnName("fax").HasMaxLength(30);
        b.Property(x => x.Email).HasColumnName("email").HasMaxLength(30);
        b.Property(x => x.Country).HasColumnName("country").HasMaxLength(30);
        b.Property(x => x.Province).HasColumnName("province").HasMaxLength(30);
        b.Property(x => x.City).HasColumnName("city").HasMaxLength(30);
        b.Property(x => x.ZipCode).HasColumnName("zip_code").HasMaxLength(30);
        b.Property(x => x.Street1).HasColumnName("street1").HasMaxLength(100);
        b.Property(x => x.Street2).HasColumnName("street2").HasMaxLength(100);
        b.Property(x => x.Note).HasColumnName("note").HasMaxLength(255);
    }
}
