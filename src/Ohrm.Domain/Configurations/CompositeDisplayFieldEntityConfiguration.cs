using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class CompositeDisplayFieldEntityConfiguration : IEntityTypeConfiguration<CompositeDisplayField>
{
    public void Configure(EntityTypeBuilder<CompositeDisplayField> b)
    {
        b.ToTable("ohrm_composite_display_field");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("composite_display_field_id").ValueGeneratedOnAdd();
    }
}
