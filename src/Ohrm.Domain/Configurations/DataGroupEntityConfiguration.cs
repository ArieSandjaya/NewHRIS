using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class DataGroupEntityConfiguration : IEntityTypeConfiguration<DataGroup>
{
    public void Configure(EntityTypeBuilder<DataGroup> b)
    {
        b.ToTable("ohrm_data_group");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(255);
        b.Property(x => x.Description).HasColumnName("description").HasMaxLength(255);
        b.Property(x => x.CanRead).HasColumnName("can_read");
        b.Property(x => x.CanCreate).HasColumnName("can_create");
        b.Property(x => x.CanUpdate).HasColumnName("can_update");
        b.Property(x => x.CanDelete).HasColumnName("can_delete");
    }
}
