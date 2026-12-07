using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class I18NLanguageEntityConfiguration : IEntityTypeConfiguration<I18NLanguage>
{
    public void Configure(EntityTypeBuilder<I18NLanguage> b)
    {
        b.ToTable("ohrm_i18n_language");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(255);
        b.Property(x => x.Code).HasColumnName("code").HasMaxLength(100);
        b.Property(x => x.Enabled).HasColumnName("enabled");
        b.Property(x => x.Added).HasColumnName("added");
        b.Property(x => x.ModifiedAt).HasColumnName("modified_at");
    }
}
