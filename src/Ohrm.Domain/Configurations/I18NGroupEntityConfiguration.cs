using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class I18NGroupEntityConfiguration : IEntityTypeConfiguration<I18NGroup>
{
    public void Configure(EntityTypeBuilder<I18NGroup> b)
    {
        b.ToTable("ohrm_i18n_group");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(255);
        b.Property(x => x.Title).HasColumnName("title").HasMaxLength(255);
    }
}
