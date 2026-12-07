using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class EmailSubscriberEntityConfiguration : IEntityTypeConfiguration<EmailSubscriber>
{
    public void Configure(EntityTypeBuilder<EmailSubscriber> b)
    {
        b.ToTable("ohrm_email_subscriber");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(100);
        b.Property(x => x.Email).HasColumnName("email").HasMaxLength(100);
        b.Property(x => x.NotificationId).HasColumnName("notification_id");
        b.HasOne(x => x.EmailNotification).WithMany().HasForeignKey(x => x.NotificationId).OnDelete(DeleteBehavior.NoAction);
    }
}
