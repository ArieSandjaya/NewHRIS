using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class I18NTranslationEntityConfiguration : IEntityTypeConfiguration<I18NTranslation>
{
    public void Configure(EntityTypeBuilder<I18NTranslation> b)
    {
        b.ToTable("ohrm_i18n_translate");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Value).HasColumnName("value").HasColumnType("longtext");
        b.Property(x => x.Customized).HasColumnName("customized");
        b.Property(x => x.ModifiedAt).HasColumnName("modified_at");
        b.Property(x => x.LangStringId).HasColumnName("lang_string_id");
        b.Property(x => x.LanguageId).HasColumnName("language_id");
        b.HasOne(x => x.LangString).WithMany().HasForeignKey(x => x.LangStringId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Language).WithMany().HasForeignKey(x => x.LanguageId).OnDelete(DeleteBehavior.NoAction);
    }
}
