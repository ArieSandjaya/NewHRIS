using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class EmailTemplateEntityConfiguration : IEntityTypeConfiguration<EmailTemplate>
{
    public void Configure(EntityTypeBuilder<EmailTemplate> b)
    {
        b.ToTable("ohrm_email_template");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Locale).HasColumnName("locale").HasMaxLength(20);
        b.Property(x => x.PerformerRole).HasColumnName("performer_role").HasMaxLength(50);
        b.Property(x => x.RecipientRole).HasColumnName("recipient_role").HasMaxLength(50);
        b.Property(x => x.Subject).HasColumnName("subject").HasMaxLength(255);
        b.Property(x => x.Body).HasColumnName("body").HasColumnType("longtext");
        b.Property(x => x.EmailId).HasColumnName("email_id");
        b.HasOne(x => x.Email).WithMany().HasForeignKey(x => x.EmailId).OnDelete(DeleteBehavior.NoAction);
    }
}
