using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class ConfigEntityConfiguration : IEntityTypeConfiguration<Config>
{
    public void Configure(EntityTypeBuilder<Config> b)
    {
        b.ToTable("hs_hr_config");
        b.HasKey(x => x.Name);
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(100).ValueGeneratedNever();
        b.Property(x => x.Value).HasColumnName("value").HasColumnType("longtext");
    }
}
