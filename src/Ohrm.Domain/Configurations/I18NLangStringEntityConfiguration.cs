using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class I18NLangStringEntityConfiguration : IEntityTypeConfiguration<I18NLangString>
{
    public void Configure(EntityTypeBuilder<I18NLangString> b)
    {
        b.ToTable("ohrm_i18n_lang_string");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.UnitId).HasColumnName("unit_id").HasMaxLength(255);
        b.Property(x => x.Value).HasColumnName("value").HasColumnType("longtext");
        b.Property(x => x.Note).HasColumnName("note").HasColumnType("longtext");
        b.Property(x => x.Version).HasColumnName("version").HasMaxLength(20);
        b.Property(x => x.GroupId).HasColumnName("group_id");
        b.HasOne(x => x.Group).WithMany().HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.NoAction);
    }
}
