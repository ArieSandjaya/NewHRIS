using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ohrm.Domain.Entities;

namespace Ohrm.Domain.Configurations;

public class ResetPasswordRequestEntityConfiguration : IEntityTypeConfiguration<ResetPasswordRequest>
{
    public void Configure(EntityTypeBuilder<ResetPasswordRequest> b)
    {
        b.ToTable("ohrm_reset_password");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.ResetEmail).HasColumnName("reset_email").HasMaxLength(60);
        b.Property(x => x.ResetRequestDate).HasColumnName("reset_request_date");
        b.Property(x => x.ResetCode).HasColumnName("reset_code").HasMaxLength(200);
        b.Property(x => x.Expired).HasColumnName("expired");
    }
}
