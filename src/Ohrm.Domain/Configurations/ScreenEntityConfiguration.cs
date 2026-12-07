using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class ScreenEntityConfiguration : IEntityTypeConfiguration<Screen>
{
    public void Configure(EntityTypeBuilder<Screen> b)
    {
        b.ToTable("ohrm_screen");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(100);
        b.Property(x => x.ActionUrl).HasColumnName("action_url").HasMaxLength(255);
        b.Property(x => x.MenuConfigurator).HasColumnName("menu_configurator").HasMaxLength(255);
        b.Property(x => x.ModuleId).HasColumnName("module_id");
        b.HasOne(x => x.Module).WithMany().HasForeignKey(x => x.ModuleId).OnDelete(DeleteBehavior.NoAction);
    }
}
