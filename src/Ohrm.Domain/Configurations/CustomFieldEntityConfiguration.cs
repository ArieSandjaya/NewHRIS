using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class CustomFieldEntityConfiguration : IEntityTypeConfiguration<CustomField>
{
    public void Configure(EntityTypeBuilder<CustomField> b)
    {
        b.ToTable("hs_hr_custom_fields");
        b.HasKey(x => x.FieldNum);
        b.Property(x => x.FieldNum).HasColumnName("field_num").ValueGeneratedOnAdd();
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(250);
        b.Property(x => x.Type).HasColumnName("type");
        b.Property(x => x.Screen).HasColumnName("screen").HasMaxLength(100);
        b.Property(x => x.ExtraData).HasColumnName("extra_data").HasMaxLength(250);
    }
}
