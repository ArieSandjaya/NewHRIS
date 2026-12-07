using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class MailEntityConfiguration : IEntityTypeConfiguration<Mail>
{
    public void Configure(EntityTypeBuilder<Mail> b)
    {
        b.ToTable("ohrm_mail_queue");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.ToList).HasColumnName("to_list").HasColumnType("longtext");
        b.Property(x => x.CcList).HasColumnName("cc_list").HasColumnType("longtext");
        b.Property(x => x.BccList).HasColumnName("bcc_list").HasColumnType("longtext");
        b.Property(x => x.Subject).HasColumnName("subject").HasMaxLength(1000);
        b.Property(x => x.Body).HasColumnName("body").HasColumnType("longtext");
        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.Property(x => x.SentAt).HasColumnName("sent_at");
        b.Property(x => x.Status).HasColumnName("status").HasMaxLength(12);
        b.Property(x => x.ContentType).HasColumnName("content_type").HasMaxLength(20);
    }
}
