using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class I18NImportErrorEntityConfiguration : IEntityTypeConfiguration<I18NImportError>
{
    public void Configure(EntityTypeBuilder<I18NImportError> b)
    {
        b.ToTable("ohrm_i18n_import_error");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.LangStringId).HasColumnName("lang_string_id");
        b.Property(x => x.LanguageId).HasColumnName("language_id");
        b.Property(x => x.ErrorName).HasColumnName("error_name");
        b.Property(x => x.ImportedBy).HasColumnName("imported_by");
        b.HasOne(x => x.LangString).WithMany().HasForeignKey(x => x.LangStringId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Language).WithMany().HasForeignKey(x => x.LanguageId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Error).WithMany().HasForeignKey(x => x.ErrorName).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.ImportedByNav).WithMany().HasForeignKey(x => x.ImportedBy).OnDelete(DeleteBehavior.NoAction);
    }
}
