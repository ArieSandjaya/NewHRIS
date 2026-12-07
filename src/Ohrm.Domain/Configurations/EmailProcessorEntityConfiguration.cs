using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class EmailProcessorEntityConfiguration : IEntityTypeConfiguration<EmailProcessor>
{
    public void Configure(EntityTypeBuilder<EmailProcessor> b)
    {
        b.ToTable("ohrm_email_processor");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.ClassName).HasColumnName("class_name").HasMaxLength(100);
        b.Property(x => x.EmailId).HasColumnName("email_id");
        b.HasOne(x => x.Email).WithMany().HasForeignKey(x => x.EmailId).OnDelete(DeleteBehavior.NoAction);
    }
}
