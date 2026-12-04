using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class I18NErrorEntityConfiguration : IEntityTypeConfiguration<I18NError>
{
    public void Configure(EntityTypeBuilder<I18NError> b)
    {
        b.ToTable("ohrm_i18n_error");
        b.HasKey(x => x.Name);
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(255).ValueGeneratedNever();
        b.Property(x => x.Message).HasColumnName("message").HasMaxLength(255);
    }
}
