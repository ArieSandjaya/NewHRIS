using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class EmailConfigurationEntityConfiguration : IEntityTypeConfiguration<EmailConfiguration>
{
    public void Configure(EntityTypeBuilder<EmailConfiguration> b)
    {
        b.ToTable("ohrm_email_configuration");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.MailType).HasColumnName("mail_type").HasMaxLength(50);
        b.Property(x => x.SentAs).HasColumnName("sent_as").HasMaxLength(250);
        b.Property(x => x.SmtpHost).HasColumnName("smtp_host").HasMaxLength(250);
        b.Property(x => x.SmtpPort).HasColumnName("smtp_port");
        b.Property(x => x.SmtpUsername).HasColumnName("smtp_username").HasMaxLength(250);
        b.Property(x => x.SmtpPassword).HasColumnName("smtp_password").HasMaxLength(512);
        b.Property(x => x.SmtpAuthType).HasColumnName("smtp_auth_type").HasMaxLength(50);
        b.Property(x => x.SmtpSecurityType).HasColumnName("smtp_security_type").HasMaxLength(50);
    }
}
