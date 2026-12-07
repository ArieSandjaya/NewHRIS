using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class UniqueIdEntityConfiguration : IEntityTypeConfiguration<UniqueId>
{
    public void Configure(EntityTypeBuilder<UniqueId> b)
    {
        b.ToTable("hs_hr_unique_id");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.LastId).HasColumnName("last_id");
        b.Property(x => x.TableName).HasColumnName("table_name").HasMaxLength(50);
        b.Property(x => x.FieldName).HasColumnName("field_name").HasMaxLength(50);
    }
}
