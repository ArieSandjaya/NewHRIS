using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class DisplayFieldEntityConfiguration : IEntityTypeConfiguration<DisplayField>
{
    public void Configure(EntityTypeBuilder<DisplayField> b)
    {
        b.ToTable("ohrm_display_field");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("display_field_id").ValueGeneratedOnAdd();
        b.Property(x => x.ClassName).HasColumnName("class_name").HasMaxLength(255);
    }
}
