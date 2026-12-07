using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class MenuItemEntityConfiguration : IEntityTypeConfiguration<MenuItem>
{
    public void Configure(EntityTypeBuilder<MenuItem> b)
    {
        b.ToTable("ohrm_menu_item");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.MenuTitle).HasColumnName("menu_title").HasMaxLength(255);
        b.Property(x => x.Level).HasColumnName("level");
        b.Property(x => x.OrderHint).HasColumnName("order_hint");
        b.Property(x => x.Status).HasColumnName("status");
        b.Property(x => x.AdditionalParams).HasColumnName("additional_params").HasColumnType("longtext");
        b.Property(x => x.ParentId).HasColumnName("parent_id");
        b.Property(x => x.ScreenId).HasColumnName("screen_id");
        b.HasOne(x => x.Parent).WithMany().HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Screen).WithMany().HasForeignKey(x => x.ScreenId).OnDelete(DeleteBehavior.NoAction);
    }
}
