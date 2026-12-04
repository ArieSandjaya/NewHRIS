using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class SubunitEntityConfiguration : IEntityTypeConfiguration<Subunit>
{
    public void Configure(EntityTypeBuilder<Subunit> b)
    {
        b.ToTable("ohrm_subunit");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(100);
        b.Property(x => x.UnitId).HasColumnName("unit_id").HasMaxLength(100);
        b.Property(x => x.Description).HasColumnName("description").HasMaxLength(400);
        b.Property(x => x.Lft).HasColumnName("lft");
        b.Property(x => x.Rgt).HasColumnName("rgt");
        b.Property(x => x.Level).HasColumnName("level");
    }
}
