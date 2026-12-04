using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class EnforcePasswordRequestEntityConfiguration : IEntityTypeConfiguration<EnforcePasswordRequest>
{
    public void Configure(EntityTypeBuilder<EnforcePasswordRequest> b)
    {
        b.ToTable("ohrm_enforce_password");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.ResetRequestDate).HasColumnName("enforce_request_date");
        b.Property(x => x.ResetCode).HasColumnName("reset_code").HasMaxLength(200);
        b.Property(x => x.Expired).HasColumnName("expired");
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
    }
}
